using System;
using Microsoft.EntityFrameworkCore.Migrations;
#nullable disable
namespace Car.Api.Migrations;
public partial class AlignDatabaseWithDesign:Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
            // Fail before narrowing columns if any existing value would be truncated.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Cars] WHERE DATALENGTH([ContainmentAction]) > 8000 OR DATALENGTH([RootCause]) > 8000 OR DATALENGTH([CorrectiveActionPlan]) > 8000 OR DATALENGTH([VerificationNotes]) > 8000 OR DATALENGTH([CancellationComment]) > 8000)
                    THROW 51000, 'A CAR stage field exceeds 4000 characters. Preserve and review it before migration.', 1;
                IF EXISTS (SELECT 1 FROM [Idempotency] i LEFT JOIN [Cars] c ON c.Id=i.CarId WHERE c.Id IS NULL)
                    THROW 51001, 'An idempotency outcome has no CAR. Review before migration.', 1;
                """);
            migrationBuilder.RenameTable(name: "History", newName: "CarHistory");
            migrationBuilder.RenameTable(name: "Outbox", newName: "NotificationOutbox");
            migrationBuilder.RenameTable(name: "Idempotency", newName: "IdempotencyRecords");
            migrationBuilder.RenameIndex(name: "IX_History_ActorId", table: "CarHistory", newName: "IX_CarHistory_ActorId");
            migrationBuilder.RenameIndex(name: "IX_History_CarId_OccurredAtUtc", table: "CarHistory", newName: "IX_CarHistory_CarId_OccurredAtUtc");
            migrationBuilder.RenameIndex(name: "IX_Outbox_CarId", table: "NotificationOutbox", newName: "IX_NotificationOutbox_CarId");
            migrationBuilder.RenameIndex(name: "IX_Outbox_DedupKey", table: "NotificationOutbox", newName: "IX_NotificationOutbox_DedupKey");
            migrationBuilder.RenameIndex(name: "IX_Outbox_SentAtUtc_NextAttemptAtUtc", table: "NotificationOutbox", newName: "IX_NotificationOutbox_SentAtUtc_NextAttemptAtUtc");
            migrationBuilder.RenameColumn(name:"StorageKey",table:"Attachments",newName:"StoredKey");
            migrationBuilder.RenameIndex(name:"IX_Attachments_StorageKey",table:"Attachments",newName:"IX_Attachments_StoredKey");
            migrationBuilder.RenameColumn(name:"Recipient",table:"NotificationOutbox",newName:"RecipientKey");
            migrationBuilder.RenameColumn(name:"PayloadJson",table:"NotificationOutbox",newName:"SafePayloadJson");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.PK_History', N'PK_CarHistory', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_History_AspNetUsers_ActorId', N'FK_CarHistory_AspNetUsers_ActorId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_History_Cars_CarId', N'FK_CarHistory_Cars_CarId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.PK_Outbox', N'PK_NotificationOutbox', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_Outbox_Cars_CarId', N'FK_NotificationOutbox_Cars_CarId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.PK_Idempotency', N'PK_IdempotencyRecords', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_Idempotency_AspNetUsers_UserId', N'FK_IdempotencyRecords_AspNetUsers_UserId', N'OBJECT';");
            migrationBuilder.AddColumn<bool>(name:"IsActive",table:"AspNetUsers",type:"bit",nullable:false,defaultValue:true);
            migrationBuilder.AddColumn<string>(name:"FieldName",table:"CarHistory",type:"nvarchar(100)",maxLength:100,nullable:false,defaultValue:"Snapshot");
            migrationBuilder.AddColumn<string>(name:"FromStatus",table:"CarHistory",type:"nvarchar(30)",maxLength:30,nullable:true);
            migrationBuilder.AddColumn<string>(name:"ToStatus",table:"CarHistory",type:"nvarchar(30)",maxLength:30,nullable:true);
            migrationBuilder.AddColumn<string>(name:"EventId",table:"NotificationOutbox",type:"nvarchar(350)",maxLength:350,nullable:false,defaultValue:"");
            migrationBuilder.AddColumn<string>(name:"EventType",table:"NotificationOutbox",type:"nvarchar(50)",maxLength:50,nullable:false,defaultValue:"");
            migrationBuilder.AddColumn<string>(name:"Operation",table:"IdempotencyRecords",type:"nvarchar(100)",maxLength:100,nullable:false,defaultValue:"Car.Create");
            migrationBuilder.AddColumn<string>(name:"StoredOutcome",table:"IdempotencyRecords",type:"nvarchar(max)",nullable:false,defaultValue:"");
            migrationBuilder.AddColumn<DateTimeOffset>(name:"CreatedAtUtc",table:"IdempotencyRecords",type:"datetimeoffset",nullable:false,defaultValue:DateTimeOffset.MinValue);
            // Populate only metadata supported by existing records; never invent historical changes.
            migrationBuilder.Sql("""
                UPDATE i SET CreatedAtUtc=c.CreatedAtUtc, StoredOutcome=CONCAT('{"carId":"', CONVERT(nvarchar(36),i.CarId), '"}')
                FROM IdempotencyRecords i JOIN Cars c ON c.Id=i.CarId;
                UPDATE NotificationOutbox SET EventId=CASE
                    WHEN RIGHT(DedupKey,LEN(CONCAT(':',Channel,':',RecipientKey)))=CONCAT(':',Channel,':',RecipientKey)
                    THEN LEFT(DedupKey,LEN(DedupKey)-LEN(CONCAT(':',Channel,':',RecipientKey))) ELSE DedupKey END,
                    EventType=CASE WHEN CarId IS NULL AND DedupKey LIKE 'overdue-digest:%' THEN 'OverdueDigest'
                    ELSE COALESCE(JSON_VALUE(CASE WHEN ISJSON(SafePayloadJson)=1 THEN SafePayloadJson ELSE '{}' END,'$.Changed'),'Legacy') END;
                """);
            migrationBuilder.DropIndex(name:"IX_Idempotency_UserId_Key",table:"IdempotencyRecords");
            migrationBuilder.CreateIndex(name:"IX_IdempotencyRecords_UserId_Operation_Key",table:"IdempotencyRecords",columns:new[]{"UserId","Operation","Key"},unique:true);
            migrationBuilder.AlterColumn<string>(name:"ContainmentAction",table:"Cars",type:"nvarchar(4000)",maxLength:4000,nullable:true,oldClrType:typeof(string),oldType:"nvarchar(max)",oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"RootCause",table:"Cars",type:"nvarchar(4000)",maxLength:4000,nullable:true,oldClrType:typeof(string),oldType:"nvarchar(max)",oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"CorrectiveActionPlan",table:"Cars",type:"nvarchar(4000)",maxLength:4000,nullable:true,oldClrType:typeof(string),oldType:"nvarchar(max)",oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"VerificationNotes",table:"Cars",type:"nvarchar(4000)",maxLength:4000,nullable:true,oldClrType:typeof(string),oldType:"nvarchar(max)",oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"CancellationComment",table:"Cars",type:"nvarchar(4000)",maxLength:4000,nullable:true,oldClrType:typeof(string),oldType:"nvarchar(max)",oldNullable:true);
            migrationBuilder.AddCheckConstraint(name:"CK_Cars_Status",table:"Cars",sql:"[Status] IN ('Draft','Open','Containment','RootCauseAnalysis','CorrectiveAction','Verification','Closed','Cancelled')");
            migrationBuilder.AddCheckConstraint(name:"CK_Cars_Severity",table:"Cars",sql:"[Severity] IN ('Low','Medium','High','Critical')");
            migrationBuilder.AddCheckConstraint(name:"CK_Cars_Source",table:"Cars",sql:"[Source] IN ('Internal Audit','Customer Complaint','Production Nonconformance','Supplier')");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
            migrationBuilder.Sql("IF EXISTS(SELECT 1 FROM IdempotencyRecords GROUP BY UserId,[Key] HAVING COUNT(*)>1) THROW 51002, 'Operation-scoped keys cannot safely downgrade to the old index.', 1;");
            migrationBuilder.DropCheckConstraint(name:"CK_Cars_Status",table:"Cars");
            migrationBuilder.DropCheckConstraint(name:"CK_Cars_Severity",table:"Cars");
            migrationBuilder.DropCheckConstraint(name:"CK_Cars_Source",table:"Cars");
            migrationBuilder.AlterColumn<string>(name:"ContainmentAction",table:"Cars",type:"nvarchar(max)",nullable:true,oldClrType:typeof(string),oldType:"nvarchar(4000)",oldMaxLength:4000,oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"RootCause",table:"Cars",type:"nvarchar(max)",nullable:true,oldClrType:typeof(string),oldType:"nvarchar(4000)",oldMaxLength:4000,oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"CorrectiveActionPlan",table:"Cars",type:"nvarchar(max)",nullable:true,oldClrType:typeof(string),oldType:"nvarchar(4000)",oldMaxLength:4000,oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"VerificationNotes",table:"Cars",type:"nvarchar(max)",nullable:true,oldClrType:typeof(string),oldType:"nvarchar(4000)",oldMaxLength:4000,oldNullable:true);
            migrationBuilder.AlterColumn<string>(name:"CancellationComment",table:"Cars",type:"nvarchar(max)",nullable:true,oldClrType:typeof(string),oldType:"nvarchar(4000)",oldMaxLength:4000,oldNullable:true);
            migrationBuilder.DropIndex(name:"IX_IdempotencyRecords_UserId_Operation_Key",table:"IdempotencyRecords");
            migrationBuilder.CreateIndex(name:"IX_Idempotency_UserId_Key",table:"IdempotencyRecords",columns:new[]{"UserId","Key"},unique:true);
            migrationBuilder.DropColumn(name:"IsActive",table:"AspNetUsers");
            migrationBuilder.DropColumn(name:"FieldName",table:"CarHistory");
            migrationBuilder.DropColumn(name:"FromStatus",table:"CarHistory");
            migrationBuilder.DropColumn(name:"ToStatus",table:"CarHistory");
            migrationBuilder.DropColumn(name:"EventId",table:"NotificationOutbox");
            migrationBuilder.DropColumn(name:"EventType",table:"NotificationOutbox");
            migrationBuilder.DropColumn(name:"Operation",table:"IdempotencyRecords");
            migrationBuilder.DropColumn(name:"StoredOutcome",table:"IdempotencyRecords");
            migrationBuilder.DropColumn(name:"CreatedAtUtc",table:"IdempotencyRecords");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.PK_CarHistory', N'PK_History', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_CarHistory_AspNetUsers_ActorId', N'FK_History_AspNetUsers_ActorId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_CarHistory_Cars_CarId', N'FK_History_Cars_CarId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.PK_NotificationOutbox', N'PK_Outbox', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_NotificationOutbox_Cars_CarId', N'FK_Outbox_Cars_CarId', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.PK_IdempotencyRecords', N'PK_Idempotency', N'OBJECT';");
            migrationBuilder.Sql("EXEC sp_rename N'dbo.FK_IdempotencyRecords_AspNetUsers_UserId', N'FK_Idempotency_AspNetUsers_UserId', N'OBJECT';");
            migrationBuilder.RenameIndex(name:"IX_CarHistory_ActorId",table:"CarHistory",newName:"IX_History_ActorId");
            migrationBuilder.RenameIndex(name:"IX_CarHistory_CarId_OccurredAtUtc",table:"CarHistory",newName:"IX_History_CarId_OccurredAtUtc");
            migrationBuilder.RenameIndex(name:"IX_NotificationOutbox_CarId",table:"NotificationOutbox",newName:"IX_Outbox_CarId");
            migrationBuilder.RenameIndex(name:"IX_NotificationOutbox_DedupKey",table:"NotificationOutbox",newName:"IX_Outbox_DedupKey");
            migrationBuilder.RenameIndex(name:"IX_NotificationOutbox_SentAtUtc_NextAttemptAtUtc",table:"NotificationOutbox",newName:"IX_Outbox_SentAtUtc_NextAttemptAtUtc");
            migrationBuilder.RenameColumn(name:"RecipientKey",table:"NotificationOutbox",newName:"Recipient");
            migrationBuilder.RenameColumn(name:"SafePayloadJson",table:"NotificationOutbox",newName:"PayloadJson");
            migrationBuilder.RenameColumn(name:"StoredKey",table:"Attachments",newName:"StorageKey");
            migrationBuilder.RenameIndex(name:"IX_Attachments_StoredKey",table:"Attachments",newName:"IX_Attachments_StorageKey");
            migrationBuilder.RenameTable(name:"CarHistory",newName:"History");
            migrationBuilder.RenameTable(name:"NotificationOutbox",newName:"Outbox");
            migrationBuilder.RenameTable(name:"IdempotencyRecords",newName:"Idempotency");
    }
}
