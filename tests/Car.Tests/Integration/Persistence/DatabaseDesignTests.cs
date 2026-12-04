using Car.Api.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;
namespace Car.Tests.Integration.Persistence;

public class DatabaseDesignTests
{
    private static CarDb Context() => new(new DbContextOptionsBuilder<CarDb>().UseSqlServer("Server=(local);Database=DesignModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
    [Fact]
    public void Business_table_names_match_the_design()
    {
        using var db = Context();
        Assert.Equal("CarHistory", db.Model.FindEntityType(typeof(CarHistory))!.GetTableName());
        Assert.Equal("NotificationOutbox", db.Model.FindEntityType(typeof(OutboxMessage))!.GetTableName());
        Assert.Equal("IdempotencyRecords", db.Model.FindEntityType(typeof(IdempotencyRecord))!.GetTableName());
        Assert.Equal("AspNetUsers", db.Model.FindEntityType(typeof(AppUser))!.GetTableName());
    }
    [Fact]
    public void Audit_and_event_fields_are_mapped()
    {
        using var db = Context();
        foreach (var name in new[] { "FieldName", "FromStatus", "ToStatus" })
            Assert.NotNull(db.Model.FindEntityType(typeof(CarHistory))!.FindProperty(name));
        foreach (var name in new[] { "EventId", "EventType" })
            Assert.NotNull(db.Model.FindEntityType(typeof(OutboxMessage))!.FindProperty(name));
        Assert.NotNull(db.Model.FindEntityType(typeof(AppUser))!.FindProperty("IsActive"));
    }
    [Fact]
    public void Idempotency_unique_key_includes_operation()
    {
        using var db = Context();
        Assert.Contains(db.Model.FindEntityType(typeof(IdempotencyRecord))!.GetIndexes(), i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { "UserId", "Operation", "Key" }));
    }
    [Fact]
    public void Upgrade_renames_tables_without_dropping_or_recreating_them()
    {
        var migration = new AlignDatabaseWithDesign();
        Assert.DoesNotContain(migration.UpOperations, o => o is DropTableOperation or CreateTableOperation);
        Assert.Equal(3, migration.UpOperations.OfType<RenameTableOperation>().Count());
        Assert.Contains(migration.UpOperations.OfType<RenameTableOperation>(), o => o.Name == "History" && o.NewName == "CarHistory");
    }
    [Fact]
    public void Business_references_are_preserved_on_account_deactivation()
    {
        using var db = Context();
        foreach (var type in new[] { typeof(Car.Domain.CorrectiveAction), typeof(CarHistory), typeof(Attachment) })
            Assert.All(db.Model.FindEntityType(type)!.GetForeignKeys(), fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
    }
}
