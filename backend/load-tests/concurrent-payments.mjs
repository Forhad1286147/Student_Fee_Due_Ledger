/**
 * Concurrent Payment Load Test & Invariant Verifier
 * Usage: node backend/load-tests/concurrent-payments.mjs
 * Optional env: BASE_URL=http://localhost:8080 CONCURRENCY=40 TOTAL_PAYMENTS=240 STUDENTS=20
 */

const BASE_URL = process.env.BASE_URL ?? "http://localhost:8080";
const CONCURRENCY = Number(process.env.CONCURRENCY ?? 40);
const TOTAL_PAYMENTS = Number(process.env.TOTAL_PAYMENTS ?? 240);
const STUDENT_COUNT = Number(process.env.STUDENTS ?? 20);

async function requestJson(path, options = {}) {
  const res = await fetch(`${BASE_URL}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      ...(options.headers ?? {}),
    },
  });
  const text = await res.text();
  let body = null;
  try {
    body = text ? JSON.parse(text) : null;
  } catch {
    body = text;
  }
  return { status: res.status, body };
}

function percentile(sorted, p) {
  if (sorted.length === 0) return 0;
  const idx = Math.min(sorted.length - 1, Math.ceil((p / 100) * sorted.length) - 1);
  return sorted[idx];
}

async function main() {
  console.log(`Target: ${BASE_URL}`);
  console.log(`Config: students=${STUDENT_COUNT}, totalRequests=${TOTAL_PAYMENTS}, concurrency=${CONCURRENCY}`);

  const health = await requestJson("/health");
  if (health.status !== 200 && health.status !== 503) {
    throw new Error(`API health check failed (${health.status}): ${JSON.stringify(health.body)}`);
  }
  console.log(`Health: ${JSON.stringify(health.body)}`);

  const branchRes = await requestJson("/branches", {
    method: "POST",
    body: JSON.stringify({ name: `Load Test Branch ${Date.now()}`, address: "Dhaka" }),
  });
  if (branchRes.status !== 201) {
    throw new Error(`Failed to create branch: ${branchRes.status} ${JSON.stringify(branchRes.body)}`);
  }
  const branch = branchRes.body;

  const programRes = await requestJson("/programs", {
    method: "POST",
    body: JSON.stringify({
      name: `Load Test Program ${Date.now()}`,
      courses: [
        { name: "Module A", fee: 6000 },
        { name: "Module B", fee: 4000 },
      ],
    }),
  });
  if (programRes.status !== 201) {
    throw new Error(`Failed to create program: ${programRes.status} ${JSON.stringify(programRes.body)}`);
  }
  const program = programRes.body;
  const courseIds = program.courses.map((c) => c.id);

  // Enroll students with 10,000 Taka payable each.
  // With 1,000 Taka per payment and 12 requests per student (= 12,000 Taka attempted),
  // up to 10 succeed per student and excess attempts trigger 422 concurrency guards!
  const students = [];
  for (let i = 0; i < STUDENT_COUNT; i++) {
    const enrollRes = await requestJson("/students", {
      method: "POST",
      body: JSON.stringify({
        name: `Load Student ${i + 1}`,
        mobile: `01700${String(100000 + i).slice(-6)}`,
        branchId: branch.id,
        programId: program.id,
        courseIds,
        discountPercent: 0,
      }),
    });
    if (enrollRes.status !== 201) {
      throw new Error(`Failed to enroll student: ${enrollRes.status} ${JSON.stringify(enrollRes.body)}`);
    }
    students.push(enrollRes.body);
  }

  const jobs = Array.from({ length: TOTAL_PAYMENTS }, (_, idx) => ({
    studentId: students[idx % students.length].id,
    amount: 1000,
    idempotencyKey: `load-${Date.now()}-${idx}`,
  }));

  let cursor = 0;
  const latencies = [];
  const statusCounts = new Map();
  const receipts = [];

  const startedAt = performance.now();

  async function worker() {
    while (true) {
      const idx = cursor++;
      if (idx >= jobs.length) return;
      const job = jobs[idx];
      const t0 = performance.now();
      const res = await requestJson(`/students/${job.studentId}/payments`, {
        method: "POST",
        headers: { "Idempotency-Key": job.idempotencyKey },
        body: JSON.stringify({ branchId: branch.id, amount: job.amount }),
      });
      const dt = performance.now() - t0;
      latencies.push(dt);
      statusCounts.set(res.status, (statusCounts.get(res.status) ?? 0) + 1);
      if (res.status === 201 && res.body?.receiptNumber) {
        receipts.push(res.body.receiptNumber);
      }
    }
  }

  await Promise.all(Array.from({ length: CONCURRENCY }, () => worker()));
  const totalMs = performance.now() - startedAt;

  latencies.sort((a, b) => a - b);

  // Verify ledger & receipt invariants
  let overpaymentCount = 0;
  for (const s of students) {
    const ledgerRes = await requestJson(`/students/${s.id}`);
    if (ledgerRes.body.totalPaid > ledgerRes.body.totalPayable || ledgerRes.body.due < 0) {
      overpaymentCount++;
    }
  }

  const sequences = receipts
    .map((r) => {
      if (r.length !== 10 || !r.startsWith(branch.branchCode)) {
        throw new Error(`Invalid receipt format: ${r}`);
      }
      return Number(r.slice(3));
    })
    .sort((a, b) => a - b);

  let gapCount = 0;
  let duplicateCount = 0;
  for (let i = 0; i < sequences.length; i++) {
    if (sequences[i] !== i + 1) {
      if (i > 0 && sequences[i] === sequences[i - 1]) duplicateCount++;
      else gapCount++;
    }
  }

  console.log("\n=== Load Test Results ===");
  console.log(`Total Duration: ${totalMs.toFixed(1)} ms (${(totalMs / 1000).toFixed(2)} s)`);
  console.log(`Throughput: ${(TOTAL_PAYMENTS / (totalMs / 1000)).toFixed(2)} req/s`);
  console.log(`Latency p50: ${percentile(latencies, 50).toFixed(1)} ms`);
  console.log(`Latency p95: ${percentile(latencies, 95).toFixed(1)} ms`);
  console.log(`Latency p99: ${percentile(latencies, 99).toFixed(1)} ms`);
  console.log(`Status Breakdown: ${JSON.stringify(Object.fromEntries(statusCounts))}`);
  console.log(`Receipts Issued: ${receipts.length}`);
  console.log(`Overpayments Detected: ${overpaymentCount}`);
  console.log(`Receipt Duplicates: ${duplicateCount}`);
  console.log(`Receipt Gaps: ${gapCount}`);

  if (overpaymentCount > 0 || duplicateCount > 0 || gapCount > 0) {
    process.exitCode = 1;
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
