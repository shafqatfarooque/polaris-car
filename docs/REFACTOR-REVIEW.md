# Repository structure review

## Phase 1: audit before changes

Baseline: main dbee0e0. Inspected all tracked source paths, Car.sln, all three .csproj files, controller request paths, shared service, EF model/snapshot/design factory, storage/notification workers, Angular bootstrap/API/models/root component, tests, and documentation.

Good: a single ASP.NET executable already serves Angular; one SQL database; Domain has no project/package references; no generic repository/CQRS bus; explicit migrations and protected provisioning; package locks and ignored runtime secrets; existing136passing tests. EF has-pending-model-changes reports no changes before refactoring.

Problems: API contains the application and infrastructure implementation in one assembly. CarService depends directly on concrete EF/Identity/configuration. Folder namespaces alone cannot enforce dependency direction. Request DTOs are grouped globally rather than by feature. Provider adapters, outbox dispatch and reminder jobs share one notifications folder. Program mixes service registration with the HTTP pipeline. Angular api.ts mixes models/auth state/endpoints; shell/template/state remain a large component. Tests mix types in one root. Documentation describes earlier layouts and must be updated. No duplicate generic abstractions were found; no reason to introduce a repository per entity or a mediator.

## Phase 2: chosen structure before refactoring

Keep Car.sln and existing application names. Add Car.Application (Domain reference only) and Car.Infrastructure (Application/Domain references plus existing implementation packages). Car.Api remains the sole executable and composition root. Use feature folders in Application (Cars, Accounts, Authentication) and focused ports for CAR persistence and identity role lookup. Existing namespaces are retained where useful for source/migration compatibility; physical projects enforce dependencies.

Infrastructure owns Persistence/Migrations, Identity, Storage, Notifications provider adapters, Outbox dispatch and BackgroundJobs. EF DbContext, existing migration IDs and tables must stay unchanged. No schema migration or database reset is needed. API controllers may continue composing EF transactions for current endpoints: moving all endpoint orchestration into use cases is separate work, not necessary for a safe structural refactor.

Angular remains a separate frontend. Move its API client/models into core and root shell into layout, without rewriting the stateful template or changing routes. Organize tests into Unit, Integration and Architecture within the existing test project; add dependency-boundary tests using existing xUnit/reflection, no new test packages. Preserve requirement docs, source PDF/CSV and untracked legacy presentation files.

## Structural constraints

No business-rule changes, new routes, renamed application, microservices, generic repository, mediator, new NuGet package or changed password policy. Existing ports are reused; only narrow CAR persistence/role lookup ports are introduced to remove actual concrete dependencies. All transaction boundaries remain on the same scoped DbContext.

## Phase 3: implemented changes

- Added Car.Application and Car.Infrastructure libraries and solution entries; the only executable remains Car.Api. No new NuGet package IDs were introduced; existing implementation dependencies moved to Infrastructure, with EF design tooling retained in the host for startup tooling.
- Moved request contracts by Cars/Accounts/Authentication feature. CarService now accepts ICarPersistence/IRoleDirectory and plain options, with no EF, Identity, IConfiguration or ASP.NET package dependency.
- Added EfCarPersistence and IdentityRoleDirectory adapters. They reuse the existing scoped DbContext/UserManager; commits and business checks remain where they were. Application port values carry staged audit/outbox data, not new tables.
- Moved storage, providers, provisioning, EF model and unchanged migration operations into Infrastructure; separated Outbox and BackgroundJobs folders. AddCarInfrastructure groups implementation registration.
- Moved frontend shell/template/styles into layout; separated core HTTP and model interfaces. Angular routes, forms, root component state and output directory remain unchanged.
- Grouped existing tests under Unit/Integration; added four architecture checks and six focused application regression cases, using existing xUnit only.
- Updated README, run guide and current architecture guide. Original requirement/design artifacts and untracked legacy files remain preserved.

## Phase 4: validation results

| Check | Result |
| --- | --- |
| dotnet restore Car.sln --use-lock-file | Passed; new project locks generated |
| dotnet restore Car.sln --locked-mode | Passed with new locks |
| dotnet build Car.sln -c Debug --no-restore | Passed, zero warnings/errors |
| dotnet test Car.sln -c Debug --no-build --no-restore |146passed,0failed,0skipped; previous136tests preserved plus10new checks |
| npm ci in Car.Ui | Passed;248packages audited,0vulnerabilities reported; npm reported existing install-script approval notices |
| npm run build in Car.Ui | Passed, production output generated without build warnings |
| EF pending-model check before/after | No pending model changes |
| EF migration SQL before/after | Identical after line-ending normalization; no new migration or schema update |
| Controller source comparison | All4existing controllers identical to baseline |
| Browser desktop/mobile | Dashboard fills1920pxviewport;390pxmobile has no document-width overflow |
| Real SQL/JWT role workflow | Passed: create201, repeat idempotency200, open/stages/close200, owner-close403, final reopen409, read-only history200; synthetic CAR-2026-0023 |

During a repeated build, the running Debug API locked its DLLs. Stopped that exact workspace process and reran build/tests successfully; no code workaround or weakened check. The old database and seed snapshots were preserved. The SQL workflow smoke check added one synthetic CAR and expected audit/outbox rows.

## Remaining architectural concerns

- Controllers still contain EF queries and transaction orchestration. The Application boundary is now real, but this is not a complete handler-per-endpoint or strictly dependency-inverted API. A later use-case extraction should have endpoint transaction/concurrency regression coverage first.
- Retained historical namespaces keep moved request types, DbContext and callers compatible. Some begin Car.Api even when implemented in a library; assembly-reference tests enforce actual direction. A namespace-only cleanup is optional, not a reason to rewrite migrations.
- Angular's root shell remains large. Independent feature component extraction is future work; no new state/routing library is justified by this structural task.
- Existing SQLite test package is currently unused; retained to avoid unrelated dependency churn. Endpoint test factory environment mutation and richer SQL/outbox/attachment integration tests remain improvement areas.
- Existing content validation, approved provider resources, external delivery/telemetry and human review gaps are unchanged by this refactor. Running unconfigured outbox delivery logs expected failures; no delivery is claimed.

No business-rule or API-route changes were requested or introduced. This work improves code boundaries; it does not certify full product acceptance.
