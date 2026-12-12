# Architectural & Domain Decisions

This document records design choices made where the assignment brief left implementation details open, the trade-offs evaluated, and what would evolve for a high-scale production deployment.

---

## 1. 10-Digit Gapless Per-Branch Receipt Numbers
- **Format:** `[3-digit BranchCode (001–999)][7-digit Sequence (0000001–9999999)]`, e.g. `0010000001`.
  - Supports up to `999` branches and `9,999,999` receipts per branch.
  - The 3-digit prefix makes the originating branch immediately identifiable by human auditors and queries.
  - If `branchCode` is omitted when creating a branch (`POST /branches`), the backend automatically assigns the next available 3-digit code; if supplied, it validates uniqueness (`409` on conflict).
- **Why `branch_receipt_counters` + `UPDATE ... RETURNING` instead of PostgreSQL `SEQUENCE`:**
  - PostgreSQL `SEQUENCE` (`nextval`) is non-transactional: if a transaction rolls back (e.g. `422` overpayment or validation failure), the sequence number is permanently lost, leaving an audit gap.
  - Instead, each branch has a row in `branch_receipt_counters (branch_id PK, last_sequence)`.
  - Inside `TakePayment`, we **first** validate all rules (`receivedAt <= now`, `amount <= due`) under a student row lock, and **only at the end of the transaction** execute:
    ```sql
    UPDATE branch_receipt_counters
    SET last_sequence = last_sequence + 1
    WHERE branch_id = @branchId
    RETURNING last_sequence;
    ```
  - If the transaction commits, the receipt number is persisted; if anything fails, PostgreSQL rolls back the counter increment too—guaranteeing **zero gaps and zero duplicates** even across multiple backend instances.
- **Reversals:** Reversed payments retain their `receipt_number` forever (`payments.receipt_number` has a `UNIQUE` index) and the number is never reassigned.

---

## 2. Multi-Instance Concurrency Control
- **Why PostgreSQL Row Locking (`FOR UPDATE`) over In-Memory Locks:**
  - Because production runs multiple backend instances concurrently, in-process locks (`SemaphoreSlim`, `lock`) only protect a single instance.
  - Both `TakePayment` and `ReversePayment` begin an explicit `ReadCommitted` PostgreSQL transaction and immediately lock the target student row:
    ```sql
    SELECT * FROM students WHERE id = @studentId FOR UPDATE
    ```
  - This serializes all concurrent payments and reversals for the **same student** across every app instance while keeping operations on different students completely parallel.
  - **Deadlock Prevention:** Both `TakePayment` and `ReversePayment` acquire the `students` lock first; only `TakePayment` subsequently updates `branch_receipt_counters` right before `INSERT` + `COMMIT` (minimizing counter row lock hold time).

---

## 3. What Is Stored in Redis & Why
1. **Read-Through Catalog Cache (`catalog:branches:all`, `catalog:programs:all`, TTL 10 min):**
   - Branches and programs (with courses) are read on nearly every UI load and change infrequently.
   - Cache keys are explicitly invalidated on `POST /branches`, `POST /programs`, and `PATCH /courses/{courseId}`.
2. **Distributed Idempotency (`Idempotency-Key` header):**
   - Keys `idemp:lock:{scope}:{key}` (30s lock TTL) and `idemp:resp:{scope}:{key}` (24h response TTL) prevent duplicate payments or reversals across multiple instances when a cashier double-clicks or retries on a flaky network.
3. **Graceful Degradation:**
   - If Redis is temporarily unreachable, catalog cache falls back to PostgreSQL and `Idempotency-Key` falls back to PostgreSQL transactional validation (`422` / `409`) instead of taking down the API, while `/health` reports Redis as `Degraded`.

---

## 4. Money Precision, Rounding & Fee Snapshots
- **Whole Taka (`long` / `bigint`):** All fee, discount, payable, and payment amounts are stored as 64-bit integers (`bigint`), eliminating floating-point rounding drift.
- **Discount Rounding:** `discountPercent` allows `0` to `100` with at most 2 decimal places (`numeric(5,2)`). Discount is computed with `MidpointRounding.AwayFromZero` so `.5` always rounds **up** (`87.5 -> 88`, `86.5 -> 87`), avoiding C#'s default Banker's rounding (`ToEven`).
- **Admission Fee Snapshot:** `enrollment_courses` copies `course_name_snapshot` and `course_fee_snapshot` at admission time. Subsequent `PATCH /courses/{courseId}` updates never alter existing students' fees, discounts, payables, or dues.

---

## 5. Timezone & Daily Collection / Reversal Semantics
- All timestamps (`created_at`, `received_at`, `reversed_at`) are persisted in PostgreSQL as UTC (`timestamptz`).
- A "day" is always interpreted in **`Asia/Dhaka` (UTC+6)** regardless of host OS timezone. `GET /branches/{branchId}/collections?date=YYYY-MM-DD` converts `[YYYY-MM-DD 00:00:00 +06:00, +1 day)` to exact UTC bounds.
- Payments are attributed to `receivedAt`'s Dhaka date and payment branch (`payment.BranchId`).
- Reversals are attributed to `reversedAt`'s Dhaka date and the **original payment's branch**, so reversing a payment days later never mutates historical daily reports.

---

## 6. Trade-offs & What Would Change in Production
- **Single-Branch Hot Counter:** Under gapless audit rules, payments within the same branch serialize briefly on `branch_receipt_counters`. Current load testing measured ~78 req/s (~4,690 req/min) on a single branch locally. In ultra-high-volume production (>1,000 TPS per branch), we would shard counters per counter/POS terminal (e.g., `[2-digit branch][2-digit counter][6-digit seq]`) while keeping each counter gapless.
- **Fail-Closed Idempotency Option:** In strict production, we would also persist a fallback `idempotency_keys` table in PostgreSQL (within the same transaction) so double-click deduplication remains active even during a Redis failover.
- **Read Replicas & Reporting:** Heavy end-of-day collection and due reports would be routed to a PostgreSQL read replica or pre-aggregated daily summary table.
- **Security & Observability:** Production would add authentication/RBAC (cashier vs admin, enforcing branch authorization from claims), rate limiting, OpenTelemetry tracing, and Prometheus metrics.
