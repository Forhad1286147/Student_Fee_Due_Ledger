# Student Fee & Due Ledger

A multi-branch student admission, fee ledger, gapless 10-digit receipting, payment reversal, and daily collection reporting system built with **.NET 10 (Clean Architecture)**, **PostgreSQL**, **Redis**, and **React 19 + TypeScript**.

---

## Project Structure

```text
├── backend/
│   ├── StudentFeeLedger.sln               # Open in Visual Studio & press F5 (http://localhost:8080)
│   ├── StudentFeeLedger.Domain/           # Entities, FeeCalculator (.5 rounds up), ReceiptNumberFormatter, Asia/Dhaka time
│   ├── StudentFeeLedger.Application/      # DTOs, Repository/Service/Infra Interfaces, FluentValidation, Services
│   ├── StudentFeeLedger.Infrastructure/   # EF Core 10 + Npgsql, FOR UPDATE locking, Migrations, Redis cache/idempotency
│   ├── StudentFeeLedger.Api/              # Controllers (11 core + 1 bonus), ExceptionHandlingMiddleware, Swagger
│   ├── load-tests/                        # Concurrent payment load test script (Node.js)
│   └── tests/
│       ├── StudentFeeLedger.UnitTests/
│       └── StudentFeeLedger.IntegrationTests/
├── frontend/                              # React 19 + TypeScript + Vite + Tailwind CSS v4 + TanStack Query
├── DECISIONS.md                           # Architecture, concurrency, Redis & rounding trade-offs
├── AI_USAGE.md                            # AI usage & human verification log
└── README.md
```

---

## Prerequisites

- **.NET 10 SDK** (`10.0.x`)
- **PostgreSQL** (`16+` / `18` running on `localhost:5432`)
- **Node.js** (`20+` / `22+`)
- **Redis** (`localhost:6379`) — recommended for catalog caching & distributed idempotency (graceful PostgreSQL fallback if offline):
  - **Windows:** Memurai Developer (`winget install Memurai.MemuraiDeveloper`) or Microsoft Garnet
  - **Docker:** `docker run -d --name redis -p 6379:6379 redis:7-alpine`

---

## 1. Running the Backend (`http://localhost:8080`)

### Configuration via Environment Variables
PostgreSQL and Redis connections can be changed via environment variables (falling back to `backend/StudentFeeLedger.Api/appsettings.Development.json`):

| Setting | Environment Variable | Alternative Env Var | Default (Development) |
| --- | --- | --- | --- |
| PostgreSQL | `ConnectionStrings__DefaultConnection` | `DATABASE_URL` | `Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=1234` |
| Redis | `ConnectionStrings__Redis` | `REDIS_URL` | `localhost:6379` |
| Backend URL | `ASPNETCORE_URLS` | — | `http://localhost:8080` |

> On startup (`Database:AutoMigrate = true`), the backend creates the PostgreSQL database if missing and applies pending EF Core migrations automatically.

### Run from Visual Studio
1. Open [`backend/StudentFeeLedger.sln`](backend/StudentFeeLedger.sln).
2. Set `StudentFeeLedger.Api` as Startup Project and press **F5** (Swagger opens at `http://localhost:8080/swagger`).

### Run from CLI
```powershell
cd backend
dotnet run --project StudentFeeLedger.Api
```

---

## 2. Running the Frontend (React 19)

### Configuration via Environment Variable
Copy `frontend/.env.example` to `frontend/.env` if you want to point to a different backend URL:

```env
VITE_API_BASE_URL=http://localhost:8080
```

### Start Dev Server
```powershell
cd frontend
npm install
npm run dev
```

Open the URL printed by Vite (typically `http://localhost:5173`).

### Implemented UI Screens
1. **Setup (Admin)** (`/setup`) — Create branches, create programs with courses, update course fees inline.
2. **ভর্তি (Admission)** (`/enroll`) — Enroll student with multi-course selection, discount %, live fee preview, and post-save summary.
3. **Student তালিকা** (`/students`) — Search students by name or mobile, inspect payable, paid, and due.
4. **Student Details** (`/students/:id`) — Course-wise fee snapshot, "টাকা নাও" form (optional Dhaka time, double-click + `Idempotency-Key` protection), payment & reversal history, "Reverse" modal with mandatory reason.
5. **দৈনিক Collection** (`/collections`) — Daily payments, reversals, and net collection by branch and `Asia/Dhaka` date.
6. **Due Report (Bonus)** (`/due-report`) — Branch outstanding due grouped by program (`GET /branches/{branchId}/due-report`).

---

## 3. Running Tests

### Backend Unit + PostgreSQL Integration Tests
Ensure PostgreSQL is running (integration tests default to `Host=localhost;Port=5432;Database=student_fee_ledger_test;Username=postgres;Password=1234`, override with `TEST_POSTGRES_CONNECTION`):

```powershell
cd backend
dotnet test StudentFeeLedger.sln
```
- **UnitTests (`32/32 Passed`):** Discount `.5` half-up rounding, 10-digit receipt formatting, `Asia/Dhaka` UTC+6 boundaries, validators, and service logic.
- **IntegrationTests (`7/7 Passed`):** Real PostgreSQL concurrency tests (10 parallel overpayment attempts -> `422`; 25 concurrent mixed payments -> zero receipt gaps/duplicates; 6 parallel reversals -> 1 OK + 5 `409`; course fee snapshot; Dhaka midnight collection & reversal immutability).

### Frontend Tests, Lint & Build
```powershell
cd frontend
npm test
npm run lint
npm run build
```

---

## 4. Load Test & Benchmark Results

Script: [`backend/load-tests/concurrent-payments.mjs`](backend/load-tests/concurrent-payments.mjs)

### Run Load Test
1. Start the backend (`http://localhost:8080`).
2. Run:
   ```powershell
   node backend/load-tests/concurrent-payments.mjs
   ```
   Optional env vars: `BASE_URL`, `CONCURRENCY` (default `40`), `TOTAL_PAYMENTS` (default `240`), `STUDENTS` (default `20`).

### Measured Results (Local Windows 11, PostgreSQL 18, 40 Concurrent Workers)
- **Workload:** 20 students (10,000 Taka payable each), 240 concurrent payment requests of 1,000 Taka each on a single branch (200 valid + 40 expected overpayment rejections)
- **Total Duration:** `3067.5 ms` (`3.07 s`)
- **Throughput:** `78.24 req/s` (~`4,694 req/min`)
- **Latency:** `p50 = 211.7 ms`, `p95 = 2245.3 ms`, `p99 = 2850.7 ms`
- **Status Breakdown:** `201 Created: 200`, `422 Unprocessable Entity: 40`
- **Invariants Verified:** `Overpayments: 0`, `Receipt Duplicates: 0`, `Receipt Gaps: 0`
