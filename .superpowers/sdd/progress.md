# SDD Progress Ledger

Task 1.1: complete (commits d12c833..deb4b28, review clean after fix round 1)
- Spec + quality: Approved (re-review)
- Controller verified: `dotnet test backend\Tindafy.sln` — 3 passed, 0 failed, net10.0
- Controller verified: `GET http://localhost:5080/api/health` → `{"status":"ok"}`
- Docker Compose runtime: NOT verified (Docker Desktop engine pipe missing on host); compose YAML matches brief
- Minor deferred to later whole-branch review: missing final newlines on some scaffold files; preview SDK pin until stable 10.0.x available

Task 1.2: complete (commits deb4b28..ba69d78, review clean)
- Spec + quality: Approved
- Controller verified: Directory.Build.props has net10.0 + TreatWarningsAsErrors
- Controller verified: `dotnet test backend\Tindafy.sln` — 5 passed, 0 failed, 0 warnings
- TDD RED/GREEN documented in task-1.2-report.md
- Minor deferred to later whole-branch review: missing final newlines on some Common files; no dedicated HttpTenantContext/ToHttpResult unit tests (brief scoped ResultTests only)

Task 1.3: complete (commits ba69d78..b4a9f75, review clean after fix round 1)
- Spec + quality: Approved (re-review)
- Controller verified: `dotnet test backend\Tindafy.sln` — Arch 1, Unit 3, Integration 6 passed
- Generic ITenantOwned filters + SaveChangesAsync(bool, ct) guard confirmed in AppDbContext
- Minor deferred to later whole-branch review: /ready uses CanConnectAsync not literal SELECT 1; IClock unused for timestamps; preview-SDK Identity package workaround; sync SaveChanges/Deleted path test gaps; UserNameIndex global uniqueness for Task 1.4

Task 1.4: complete (commits b4a9f75..7696bdd, review clean after fix round 1)
- Spec + quality: Approved (re-review)
- Controller verified: `dotnet test backend\Tindafy.sln` — Arch 1, Unit 3, Integration 14 passed, 0 failed
- Auth: register-org / login / refresh rotation / logout / me / select-branch with HttpOnly SameSite=Lax cookies
- Fix round 1: RefreshToken.BranchId preserves branch across refresh when access cookie missing/expired
- Minor deferred to later whole-branch review: empty 401/429 without ProblemDetails on some paths; concurrent duplicate-register race via CreateAsync; missing some happy-path login/select-branch/cross-tenant tests; select-branch silent no-op if refresh cookie absent; NETSDK1057 preview notice

Task 1.5: complete (commits 7696bdd..4d94ffc, review clean)
- Spec + quality: Approved
- Controller verified: `dotnet test backend\Tindafy.sln` — Arch 1, Unit 3, Integration 23 passed, 0 failed
- Controller resolved ⚠️: Branch (OrganizationId,Code) unique index present; UserBranch PK (UserId,BranchId); AppUser ITenantOwned filter; is_demo claim → HttpTenantContext.IsDemo; demo block scoped to user PATCH per brief
- Minor deferred to later whole-branch review: stale JWT after role/deactivation; demo write-block only on user PATCH; settings PUT cannot null optional strings; OrgSettingsTests demoOwner cruft; Program.cs BOM/blank-line noise; role validator .WithMessage polish

Task 1.6: complete (commits 4d94ffc..34d3030, review clean)
- Spec + quality: Approved
- Controller verified: Co-authored-by trailer present; `npm --prefix frontend run lint` pass; Vitest 23/23; `npm --prefix frontend run build` pass (12 routes + Proxy)
- Controller resolved ⚠️: trailer confirmed; lint/test/build re-run clean; shell has 390px bottom nav + desktop sidebar in code (`nav.tsx` / `AppShell.tsx`); live authenticated chrome not exercised (API :5080 down) — acceptable for this task
- Minor deferred to later whole-branch review: `nextPath` accepts `/app` prefix too loosely (`/apple`); safe-area vs `pb-16` mismatch; WorkspaceGate login redirect drops `next`; shell hardcodes PHP label vs settings currency
