# Refactor file manifest

Generated from the staged refactor against baseline dbee0e0. Original files are moved or retained; no original requirement/design/seed file is removed.

| Change | Previous path | Current path |
| --- | --- | --- |
| Updated |  | Car.sln |
| Updated |  | PROJECT-MEMORY.md |
| Updated |  | README.md |
| Updated |  | RUN-LOCAL.md |
| Updated |  | docs/ARCHITECTURE.md |
| Updated |  | docs/IMPLEMENTATION-STATUS.md |
| Created |  | docs/REFACTOR-REVIEW.md |
| Updated |  | src/Car.Api/Car.Api.csproj |
| Updated |  | src/Car.Api/Program.cs |
| Updated |  | src/Car.Api/packages.lock.json |
| Created |  | src/Car.Application/Car.Application.csproj |
| Moved | src/Car.Api/Application/ApiFault.cs | src/Car.Application/Common/ApiFault.cs |
| Moved | src/Car.Api/Application/AccountRoles.cs | src/Car.Application/Features/Accounts/AccountRoles.cs |
| Moved | src/Car.Api/Contracts/CreateAccountInput.cs | src/Car.Application/Features/Accounts/Contracts/CreateAccountInput.cs |
| Moved | src/Car.Api/Contracts/LoginInput.cs | src/Car.Application/Features/Authentication/Contracts/LoginInput.cs |
| Moved | src/Car.Api/Application/CarService.cs | src/Car.Application/Features/Cars/CarService.cs |
| Created |  | src/Car.Application/Features/Cars/CarServiceOptions.cs |
| Moved | src/Car.Api/Contracts/CarInput.cs | src/Car.Application/Features/Cars/Contracts/CarInput.cs |
| Moved | src/Car.Api/Contracts/CarInputBase.cs | src/Car.Application/Features/Cars/Contracts/CarInputBase.cs |
| Moved | src/Car.Api/Contracts/CommentInput.cs | src/Car.Application/Features/Cars/Contracts/CommentInput.cs |
| Moved | src/Car.Api/Contracts/DraftInput.cs | src/Car.Application/Features/Cars/Contracts/DraftInput.cs |
| Moved | src/Car.Api/Contracts/ReassignInput.cs | src/Car.Application/Features/Cars/Contracts/ReassignInput.cs |
| Moved | src/Car.Api/Contracts/StageInput.cs | src/Car.Application/Features/Cars/Contracts/StageInput.cs |
| Moved | src/Car.Api/Contracts/TransitionInput.cs | src/Car.Application/Features/Cars/Contracts/TransitionInput.cs |
| Created |  | src/Car.Application/Features/Cars/Ports/AuditEntry.cs |
| Created |  | src/Car.Application/Features/Cars/Ports/ICarPersistence.cs |
| Created |  | src/Car.Application/Features/Cars/Ports/IRoleDirectory.cs |
| Created |  | src/Car.Application/Features/Cars/Ports/PendingNotification.cs |
| Created |  | src/Car.Application/GlobalUsings.cs |
| Created |  | src/Car.Application/packages.lock.json |
| Moved | src/Car.Api/Infrastructure/Notifications/ReminderJob.cs | src/Car.Infrastructure/BackgroundJobs/ReminderJob.cs |
| Created |  | src/Car.Infrastructure/Car.Infrastructure.csproj |
| Created |  | src/Car.Infrastructure/DependencyInjection.cs |
| Created |  | src/Car.Infrastructure/GlobalUsings.cs |
| Created |  | src/Car.Infrastructure/Identity/IdentityRoleDirectory.cs |
| Moved | src/Car.Api/Infrastructure/Notifications/ConfiguredNotificationSender.cs | src/Car.Infrastructure/Notifications/ConfiguredNotificationSender.cs |
| Moved | src/Car.Api/Infrastructure/Notifications/INotificationSender.cs | src/Car.Infrastructure/Notifications/INotificationSender.cs |
| Moved | src/Car.Api/Infrastructure/Notifications/ITeamsNotificationSender.cs | src/Car.Infrastructure/Notifications/ITeamsNotificationSender.cs |
| Moved | src/Car.Api/Infrastructure/Notifications/TeamsNotificationSender.cs | src/Car.Infrastructure/Notifications/TeamsNotificationSender.cs |
| Moved | src/Car.Api/Infrastructure/Notifications/OutboxDispatcher.cs | src/Car.Infrastructure/Outbox/OutboxDispatcher.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/AppUser.cs | src/Car.Infrastructure/Persistence/AppUser.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/Attachment.cs | src/Car.Infrastructure/Persistence/Attachment.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/CarDb.cs | src/Car.Infrastructure/Persistence/CarDb.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/CarHistory.cs | src/Car.Infrastructure/Persistence/CarHistory.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/DesignTimeFactory.cs | src/Car.Infrastructure/Persistence/DesignTimeFactory.cs |
| Created |  | src/Car.Infrastructure/Persistence/EfCarPersistence.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/IdempotencyRecord.cs | src/Car.Infrastructure/Persistence/IdempotencyRecord.cs |
| Moved | src/Car.Api/Migrations/20261204071112_InitialCreate.Designer.cs | src/Car.Infrastructure/Persistence/Migrations/20261204071112_InitialCreate.Designer.cs |
| Moved | src/Car.Api/Migrations/20261204071112_InitialCreate.cs | src/Car.Infrastructure/Persistence/Migrations/20261204071112_InitialCreate.cs |
| Moved | src/Car.Api/Migrations/CarDbModelSnapshot.cs | src/Car.Infrastructure/Persistence/Migrations/CarDbModelSnapshot.cs |
| Moved | src/Car.Api/Infrastructure/Persistence/OutboxMessage.cs | src/Car.Infrastructure/Persistence/OutboxMessage.cs |
| Moved | src/Car.Api/Infrastructure/Provisioning/Bootstrap.cs | src/Car.Infrastructure/Provisioning/Bootstrap.cs |
| Moved | src/Car.Api/Infrastructure/Provisioning/DemoAccounts.cs | src/Car.Infrastructure/Provisioning/DemoAccounts.cs |
| Moved | src/Car.Api/Infrastructure/Storage/IAttachmentStore.cs | src/Car.Infrastructure/Storage/IAttachmentStore.cs |
| Moved | src/Car.Api/Infrastructure/Storage/PrivateFileStore.cs | src/Car.Infrastructure/Storage/PrivateFileStore.cs |
| Moved | src/Car.Api/Infrastructure/Storage/StoredEvidence.cs | src/Car.Infrastructure/Storage/StoredEvidence.cs |
| Created |  | src/Car.Infrastructure/packages.lock.json |
| Updated |  | src/Car.Ui/README.md |
| Moved | src/Car.Ui/src/app/api.ts | src/Car.Ui/src/app/core/http/api.ts |
| Created |  | src/Car.Ui/src/app/core/models/car.models.ts |
| Moved | src/Car.Ui/src/app/app.css | src/Car.Ui/src/app/layout/app.css |
| Moved | src/Car.Ui/src/app/app.html | src/Car.Ui/src/app/layout/app.html |
| Moved | src/Car.Ui/src/app/app.ts | src/Car.Ui/src/app/layout/app.ts |
| Moved | src/Car.Ui/src/app/dashboard.css | src/Car.Ui/src/app/layout/dashboard.css |
| Moved | src/Car.Ui/src/app/login.css | src/Car.Ui/src/app/layout/login.css |
| Moved | src/Car.Ui/src/app/shell.css | src/Car.Ui/src/app/layout/shell.css |
| Updated |  | src/Car.Ui/src/main.ts |
| Created |  | tests/Car.Tests/Architecture/DependencyTests.cs |
| Moved | tests/Car.Tests/EndpointSecurityTests.cs | tests/Car.Tests/Integration/Api/EndpointSecurityTests.cs |
| Moved | tests/Car.Tests/PrivateStoreTests.cs | tests/Car.Tests/Integration/Storage/PrivateStoreTests.cs |
| Created |  | tests/Car.Tests/Unit/Application/CarServiceTests.cs |
| Moved | tests/Car.Tests/DomainTests.cs | tests/Car.Tests/Unit/Domain/DomainTests.cs |
| Moved | tests/Car.Tests/TeamsNotificationTests.cs | tests/Car.Tests/Unit/Notifications/TeamsNotificationTests.cs |
| Updated |  | tests/Car.Tests/packages.lock.json |
