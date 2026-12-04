# Monolithic architecture and folder structure

CAR is a layered monolith: one ASP.NET Core host serves the compiled Angular UI, executes application/domain rules, uses one SQL Server database, stores evidence privately and runs notification/reminder workers in the same process. Multiple source projects do not make it microservices. There are no independently deployed services, network calls between application layers, or extra databases.

```text
polaris-car/
|-- Car.sln
|-- global.json
|-- dotnet-tools.json
|-- src/
|   |-- Car.Api/                       # Single executable / composition root
|   |   |-- Program.cs                # DI, JWT, HTTP pipeline and CLI entry points
|   |   |-- appsettings.json           # Nonsecret local defaults
|   |   |-- Controllers/              # HTTP endpoints and permission checks
|   |   |-- Contracts/                # Validated request DTOs
|   |   |-- Application/              # CAR orchestration, audit and outbox enqueue
|   |   |-- Infrastructure/
|   |   |   |-- Persistence/          # EF Core DbContext/entities/design-time factory
|   |   |   |-- Storage/              # Private encrypted evidence store
|   |   |   |-- Notifications/        # Email/Teams adapters, outbox and reminder workers
|   |   |   `-- Provisioning/         # Protected seed and local account commands
|   |   |-- Migrations/               # Versioned SQL Server schema migrations
|   |   `-- wwwroot/                  # Generated Angular output; ignored by Git
|   |-- Car.Domain/                   # Pure C# business rules; no EF/HTTP dependencies
|   |   |-- Workflow.cs
|   |   |-- EvidenceRules.cs
|   |   `-- NotificationRules.cs
|   `-- Car.Ui/                       # Angular frontend source and package lock
|       |-- public/assets/            # Local Polaris logo
|       `-- src/
|           |-- app/                  # Templates, UI behavior, API client, component CSS
|           `-- styles.css            # Global typography and form styles
|-- tests/Car.Tests/                   # Domain, API security, storage and adapter tests
|-- data/car-seed.csv                  # Original supplied synthetic snapshots
|-- docs/                             # Requirements, decisions, runbooks and verification
|-- briefing-deck/                    # Original briefing PDF
|-- DESIGN-PHASE.html                 # Consolidated user-selected design baseline
|-- README.md
|-- RUN-LOCAL.md
|-- PROJECT-MEMORY.md
|-- .local/                           # Ignored machine-specific runtime data and secrets
|   |-- evidence/
|   |-- keys/
|   |-- browser/                      # Local Playwright tooling
|   `-- *ACCESS.txt                    # Private synthetic demo credentials
`-- tmp/                              # Ignored temporary scripts, renders and screenshots
```

## Boundaries

- Controllers translate HTTP inputs/results and enforce endpoint policies. Application orchestrates CAR operations and atomic audit/outbox changes.
- Domain defines workflow, role inheritance, evidence limits and notification recipients. It references neither ASP.NET Core nor EF Core.
- Infrastructure implements persistence, encrypted files and external notification adapters. Program.cs composes them into one local process.
- Angular calls the same-origin host through its central bearer-token API service. The host serves its production build; no separate production frontend server is needed.
- The SQL Server database is `.\SQLEXPRESS / PolarisCar`. Attachment bytes are outside SQL and outside wwwroot.

## Implementation choices

Folders separate responsibilities inside the API project; a new project is not required for each folder. Existing Car.Api namespaces are preserved so this reorganisation does not change public type names, migration metadata, dependency registration or test references. Migrations remain at the conventional project-root path.

The Domain project remains deliberately small. Splitting it into empty layers, adding generic repositories over EF Core or introducing microservices would not improve this local use case. Larger Angular feature/component extraction can happen when behavior changes warrant it; this update does not claim that the single root component is already split into feature modules.

## Runtime and repository hygiene

.local and tmp are not application layers. They hold private local runtime data and verification artifacts and are ignored by Git. bin, obj, node_modules, .angular and wwwroot build output are also ignored. Never move keys, demo passwords or evidence into tracked source folders.

Legacy untracked DESIGN-PHASE.md, ER-DIAGRAM.html and TEAM-TASKS.html were preserved; DESIGN-PHASE.html remains the consolidated design document. No original source PDF or seed CSV was deleted.

## Verification

After folder moves:136tests passed,zero failed,zero skipped. Angular production build passed without warnings. Browser check at1920px confirmed dashboard starts at(0,0) and fills viewport width;390px mobile check found no page-width overflow. No database migration was introduced by this source reorganisation.
