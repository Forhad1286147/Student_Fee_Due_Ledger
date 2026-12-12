# Student Fee & Due Ledger — Backend (.NET 10 Clean Architecture)

A multi-branch student enrollment, fee ledger, gapless 10-digit receipting, payment reversal, and daily collection reporting system built with **.NET 10**, **PostgreSQL**, and **Redis**.

---

## Architecture Overview

The backend follows **Clean Architecture** directly under `backend/` (without a `src/` wrapper) and keeps tests separated under `backend/tests/`:

```text
backend/
├── StudentFeeLedger.sln                   # Open in Visual Studio & press F5 (http://localhost:8080)
├── StudentFeeLedger.Domain/               # Entities, FeeCalculator, ReceiptNumberFormatter, BangladeshTime, Exceptions
├── StudentFeeLedger.Application/          # DTOs, Repository/Service/Infra Interfaces, FluentValidation, Services
├── StudentFeeLedger.Infrastructure/       # EF Core 10 (Npgsql), FOR UPDATE locking, Migrations, Redis cache/idempotency
├── StudentFeeLedger.Api/                  # Controllers, ExceptionHandlingMiddleware, Swagger, HealthChecks (port 8080)
├── load-tests/                            # Concurrent payment load test script (Node.js)
└── tests/
    ├── StudentFeeLedger.UnitTests/        # Domain & Application unit tests (xUnit + Shouldly + NSubstitute)
    └── StudentFeeLedger.IntegrationTests/ # Real PostgreSQL concurrency, gapless receipt & timezone tests
```

---

## Prerequisites

- **.NET 10 SDK** (`10.0.x`)
- **PostgreSQL** (`16+` / `18` running on `localhost:5432`)
- **Redis** (`localhost:6379`) — optional in local dev (graceful DB fallback), recommended for caching & distributed idempotency:
  - **Windows:** [Memurai Developer](https://www.memurai.com/) (`winget install Memurai.MemuraiDeveloper`) or Microsoft Garnet
  - **Docker:** `docker run -d --name redis -p 6379:6379 redis:7-alpine`
- **Node.js** (`18+`, only needed to run the load test script)

---

## Configuration (Environment Variables)

The backend runs on **`http://localhost:8080`** by default and supports overriding PostgreSQL and Redis connections via environment variables:

| Purpose | Environment Variable (Preferred) | Alternative Env Var | Default (`appsettings.Development.json`) |
| --- | --- | --- | --- |
| PostgreSQL | `ConnectionStrings__DefaultConnection` | `DATABASE_URL` | `Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=1234` |
| Redis | `ConnectionStrings__Redis` | `REDIS_URL` | `localhost:6379` |
| Listen URL | `ASPNETCORE_URLS` | — | `http://localhost:8080` |

> On startup (`Database:AutoMigrate = true`), the API automatically creates the target PostgreSQL database if missing and applies pending EF Core migrations.

---

## Running the Backend

### Option 1: Visual Studio
1. Open [`backend/StudentFeeLedger.sln`](backend/StudentFeeLedger.sln).
2. Set `StudentFeeLedger.Api` as the Startup Project.
3. Press **F5** (or **Ctrl+F5**) — Swagger UI opens at `http://localhost:8080/swagger`.

### Option 2: CLI (`dotnet run`)
```powershell
cd backend
dotnet run --project StudentFeeLedger.Api
```

API endpoints will be available at `http://localhost:8080`:
- `GET /health` — PostgreSQL & Redis health check
- `POST /branches`, `GET /branches`
- `POST /programs`, `GET /programs`
- `PATCH /courses/{courseId}`
- `POST /students`, `GET /students?search=&branchId=`, `GET /students/{studentId}`
- `POST /students/{studentId}/payments` *(supports `Idempotency-Key` header)*
- `POST /payments/{paymentId}/reversal` *(supports `Idempotency-Key` header)*
- `GET /branches/{branchId}/collections?date=YYYY-MM-DD`
- `GET /branches/{branchId}/due-report` *(Bonus: branch due grouped by program)*

---

## Running Tests

### Unit + PostgreSQL Integration Tests
Ensure PostgreSQL is running (integration tests use `TEST_POSTGRES_CONNECTION`, defaulting to `Host=localhost;Port=5432;Database=student_fee_ledger_test;Username=postgres;Password=1234`):

```powershell
cd backend
dotnet test StudentFeeLedger.sln
```

Run only unit tests (no DB required):
```powershell
dotnet test backend/tests/StudentFeeLedger.UnitTests/StudentFeeLedger.UnitTests.csproj
```

---

## Load Test & Benchmark Results

Script: [`backend/load-tests/concurrent-payments.mjs`](backend/load-tests/concurrent-payments.mjs)

### How to Run
1. Start the API (`http://localhost:8080`).
2. Run the load test script:
   ```powershell
   node backend/load-tests/concurrent-payments.mjs
   ```
   Optional overrides: `BASE_URL`, `CONCURRENCY` (default `40`), `TOTAL_PAYMENTS` (default `240`), `STUDENTS` (default `20`).

### Measured Results (Local Windows 11, PostgreSQL 18, 40 Concurrent Workers)
- **Workload:** 20 students (10,000 Taka payable each), 240 concurrent payment requests of 1,000 Taka each on a single branch (200 expected valid + 40 expected overpayment rejections)
- **Total Duration:** `3067.5 ms` (`3.07 s`)
- **Throughput:** `78.24 req/s` (~`4,694 req/min`)
- **Latency:** `p50 = 211.7 ms`, `p95 = 2245.3 ms`, `p99 = 2850.7 ms`
- **HTTP Status Breakdown:** `201 Created`: `200`, `422 Unprocessable Entity`: `40`
- **Ledger Invariants Verified:**
  - `Overpayments Detected`: **0**
  - `Receipt Duplicates`: **0**
  - `Receipt Gaps`: **0** (all 200 receipts strictly sequential 10-digit numbers)
