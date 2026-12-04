# Modular monolith architecture

CAR is a single deployed ASP.NET Core backend with a same-origin Angular frontend and one SQL Server database. Domain, Application and Infrastructure are libraries inside that deployment, not separate services. There is no inter-service network, distributed transaction, mediator, generic repository or new infrastructure requirement.

## Current project structure

```text
Car.sln
src/
  Car.Api/                            # Only backend executable
    Controllers/                      # Existing HTTP routes, auth, request coordination
    Program.cs                        # Composition root and HTTP pipeline
    appsettings.json                  # Nonsecret local defaults
    wwwroot/                          # Generated Angular output; ignored
  Car.Application/                    # References Domain only; no NuGet dependencies
    Features/
      Cars/
        CarService.cs                 # Shared CAR use-case operations
        CarServiceOptions.cs          # Plant timezone and public origin
        Contracts/                    # CAR request DTOs; wire shapes unchanged
        Ports/                        # Focused persistence/role lookup boundaries
      Accounts/                       # Account role policy and create-account contract
      Authentication/Contracts/       # Login request
    Common/ApiFault.cs                # Existing status-bearing operation error
  Car.Domain/                         # No project/package references
    Entities/                         # CorrectiveAction
    Enums/                            # Status and severity
    Security/                         # Actor and business role inheritance
    Workflow/                         # Transitions and required evidence
    Evidence/                         # File allowlist/content rules
    Notifications/                    # Event recipients and safe payload rules
  Car.Infrastructure/                 # References Application and Domain
    Persistence/
      CarDb.cs                        # EF/Identity DbContext
      EfCarPersistence.cs             # Implements scoped CAR persistence port
      Migrations/                     # Existing migration IDs/model; unchanged SQL
      ...                             # Existing mapped entities/design-time factory
    Identity/IdentityRoleDirectory.cs  # Implements application role-lookup port
    Storage/                          # Private encrypted evidence storage
    Notifications/                    # ACS/Teams provider adapters and sender contracts
    Outbox/                           # Retry dispatcher
    BackgroundJobs/                   # Reminder worker
    Provisioning/                     # Protected local seed/user commands
    DependencyInjection.cs            # AddCarInfrastructure registration
  Car.Ui/                             # Angular frontend, package/lock/config retained
    public/assets/                    # Polaris branding
    src/app/
      core/http/api.ts                # Existing central HTTP client and memory-only JWT
      core/models/car.models.ts       # Typed API data models
      layout/                         # Existing root shell, template and component CSS
      app.config.ts                   # Frontend providers
      app.routes.ts                   # Existing routing configuration
    src/styles.css                    # Global typography/forms
    src/main.ts                       # Bootstrap
 tests/Car.Tests/                     # Existing test project; no new test package
    Unit/Domain/                      # Workflow/recipient/file-rule tests
    Unit/Application/                 # CAR staging/version/role/dedup regression tests
    Unit/Notifications/               # Teams payload/routing tests
    Integration/Api/                  # WebApplicationFactory security tests
    Integration/Storage/              # Encrypted filesystem tests
    Architecture/                     # Assembly dependency and single-host tests
 docs/                                # Requirements, reviews, decisions and runbooks
 data/car-seed.csv                     # Original supplied snapshots
 briefing-deck/                        # Original use-case PDF
 DESIGN-PHASE.html                    # User-selected original design baseline
 .local/                              # Ignored private credentials/evidence/keys/tooling
 tmp/                                 # Ignored temporary verification artifacts
```

## Project dependency diagram

An arrow means a compile-time project reference, not an HTTP call.

```mermaid
graph TD
    Api[Car.Api - executable] --> Application[Car.Application]
    Api --> Infrastructure[Car.Infrastructure]
    Application --> Domain[Car.Domain]
    Infrastructure --> Application
    Infrastructure --> Domain
    Tests[Car.Tests] --> Api
    Tests --> Domain
    Ui[Car.Ui - Angular] -. HTTPS and JWT .-> Api
    Infrastructure -. EF Core .-> SQL[(SQL Server)]
```

Car.Tests can reach application/infrastructure types through the API project's transitive references. Architecture tests explicitly assert that Domain has no outward project/framework dependency, Application references only Domain, Infrastructure never references the executable, and the API is the sole backend entry point.

## Explain a request

1. Angular sends a request with the in-memory JWT over same-origin HTTPS.
2. API authentication/authorization checks the token and CAR role. Existing controllers retain their routes, DTOs, endpoint policies and transaction ownership.
3. Application coordinates loading, assignment validation, version checks, CAR view construction, audit staging and safe notification enqueueing.
4. Domain checks workflow, ownership, required fields and business role inheritance without EF/HTTP dependencies.
5. Infrastructure implements application ports using the same scoped DbContext and Identity user manager. It stages history/outbox changes on the existing unit of work; it does not add an extra SaveChanges or commit.
6. The controller's existing EF transaction/SaveChanges commits the CAR, audit and outbox. The background dispatcher sends committed notifications later. A provider failure never rolls back the CAR action.

Read Program.cs, Controllers/CarsController.cs, Car.Application/Features/Cars/CarService.cs, Car.Domain/Workflow/CarWorkflow.cs, Car.Infrastructure/Persistence/EfCarPersistence.cs, then Car.Infrastructure/Outbox/OutboxDispatcher.cs.

## Why these abstractions exist

ICarPersistence isolates the existing application service from concrete EF entities/tracking APIs. Its narrow operations find a CAR, stage its original version, stage an audit entry and stage/check a notification; the caller still owns commit. AuditEntry/PendingNotification are immutable port values, not duplicate mapped entities.

IRoleDirectory isolates role lookup from UserManager<AppUser>. These two ports remove actual outgoing dependencies and permit focused application regression tests. No interface was introduced for every class. Existing storage/sender interfaces remain in Infrastructure because their consumers are currently host/adapter code; Application does not reference them.

## Compatibility and migrations

Existing public namespaces are intentionally retained for moved implementation and request types. For example, Car.Api.Application.CarService now physically belongs to the Car.Application assembly. This temporary historical prefix avoids a broad source compatibility rename; assembly boundaries enforce actual dependencies. Newly introduced ports use Car.Application and adapters use Car.Infrastructure namespaces. The convention is documented rather than pretending all namespaces already match project names.

CarDb and mapped entities retain their CLR names and namespace identities. Migrations moved with persistence, preserving their IDs, namespace and generated operations. The design-time factory is in Infrastructure. Use:

```powershell
dotnet tool run dotnet-ef migrations list --project src/Car.Infrastructure --startup-project src/Car.Api
dotnet tool run dotnet-ef database update --project src/Car.Infrastructure --startup-project src/Car.Api
```

The API still owns UserSecretsId and runtime content root. Existing database, private keys/evidence paths, same-origin frontend output and protected CLI commands retain their behavior. No database update or new migration was needed by this refactor. Before/after migration SQL is identical; EF reports no pending model changes.

## Pragmatic limits

This is a modular monolith with feature-oriented application organization, not a claim of fully isolated bounded contexts. Controllers still query EF and coordinate some endpoint transactions. Extracting every operation into handlers or adding repositories would expand scope and risk business changes, so this refactor deliberately does not do that.

The Angular shell is still a large stateful component; its API/models and physical layout responsibilities are separated, but extracting independent feature components needs a separate focused change and browser coverage. Existing unused SQLite test dependency is retained rather than silently altering the test dependency baseline. Existing tests lack complete database/outbox/reminder/attachment-race coverage, and the test factory's process-wide environment setup is a further improvement opportunity.

Requirement documents and earlier decision/review records remain preserved as history. Current commands are in README/RUN-LOCAL and current assessment/validation is in REFACTOR-REVIEW.md. Untracked legacy presentation files were neither deleted nor added. No credentials, runtime evidence, generated output or .local/tmp data is committed.

Subsequent schema alignment: `AlignDatabaseWithDesign` intentionally renames business tables and adds planned metadata/constraints. The no-schema-change statement above describes the earlier architecture-only refactor. Current schema/preservation evidence is in [database design alignment](DATABASE-DESIGN-ALIGNMENT.md).
