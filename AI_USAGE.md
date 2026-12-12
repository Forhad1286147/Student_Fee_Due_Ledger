# AI Usage Log

## Tools Used
- **Antigravity (AI Coding Assistant):** Used for architecture planning, .NET 10 Clean Architecture scaffolding, EF Core/PostgreSQL concurrency design, React 19 UI implementation, unit/integration test generation, and documentation drafting.

## Where AI Made Mistakes or Needed Correction (and How They Were Caught)
1. **NuGet `.NET 11` Package Auto-Resolution (`NU1202` / `NU1605`):**
   - When adding packages without explicit version pins, `dotnet add package` selected `11.0.x` previews/releases incompatible with `net10.0`.
   - **Caught via:** `dotnet build` failing with `NU1202` and `NU1107` (`Microsoft.AspNetCore.OpenApi` vs `Swashbuckle.AspNetCore`), resolved by pinning `10.0.15` / `Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4` and removing duplicate OpenAPI template package.
2. **`WebApplicationFactory` Configuration Timing in Integration Tests:**
   - Initial `AddInfrastructure(builder.Configuration)` read the default `appsettings.json` connection string before `WebApplicationFactory.ConfigureAppConfiguration` applied test settings, causing `28P01` auth failure against PostgreSQL.
   - **Caught via:** Running `dotnet test` against local PostgreSQL 18; fixed by switching `AddDbContext` / `AddSingleton<IConnectionMultiplexer>` to resolve `IConfiguration` lazily via `IServiceProvider` and calling `builder.UseSetting(...)` in `LedgerApiFactory`.
3. **React 19 Compiler & `oxlint` Warnings in `BranchContext`:**
   - Initial `BranchContext` used `useEffect` + `setState` to auto-select the first branch and exported both the provider and hook from one file.
   - **Caught via:** `npm run lint` (`oxlint`) flagging `react(set-state-in-effect)` and `react(only-export-components)`; refactored to derive the active branch during render and split `useBranchContext` into its own file.
4. **IEEE-754 Float Rounding Drift in Client Fee Preview:**
   - Standard JS floating-point math (`1000 * 14.55 / 100`) can produce `145.49999999999997` instead of `145.5`.
   - **Caught via:** Reviewing C# `decimal` vs JS `number` parity; implemented integer basis-point arithmetic in `frontend/src/utils/feeCalculator.ts` and verified with Vitest unit tests.
