using System.Globalization;
using System.Text.Json;
using Car.Domain;
using CsvHelper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Car.Api.Infrastructure.Provisioning;

public static class Bootstrap
{
    public static async Task RunAsync(IServiceProvider services, string seedFile, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CarDb>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        var password = Environment.GetEnvironmentVariable("CAR_BOOTSTRAP_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Set CAR_BOOTSTRAP_PASSWORD locally before bootstrap. Never put it in Git or prompts.");
        foreach (var role in CarRoles.All)
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));
        using var reader = new StreamReader(new FileStream(seedFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
        var records = csv.GetRecords<SeedRow>().ToList();
        if (records.Count != 20 || records.Select(x => x.Number).Distinct().Count() != 20)
            throw new InvalidDataException("Expected 20 unique seed snapshots.");
        var aliases = records.SelectMany(x => new[] { x.Initiator, x.Owner, x.Approver }).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        aliases.Add("bootstrap@acme.test");
        aliases.Add("no-role@acme.test");
        var mapping = new Dictionary<string, AppUser>();
        foreach (var alias in aliases)
        {
            var user = await users.FindByNameAsync(alias);
            if (user is null)
            {
                user = new()
                {
                    UserName = alias,
                    Email = alias,
                    DisplayName = alias.Split('@')[0],
                    EmailConfirmed = true
                };
                var result = await users.CreateAsync(user, password);
                if (!result.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
            }
            string? role = alias.StartsWith("initiator-") ? CarRoles.Initiator : alias.StartsWith("owner-") ? CarRoles.Owner : alias.StartsWith("approver-") ? CarRoles.Approver : null;
            if (role != null && !await users.IsInRoleAsync(user, role))
                await users.AddToRoleAsync(user, role);
            mapping[alias] = user;
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        int inserted = 0, skipped = 0;
        foreach (var row in records)
        {
            var prior = await db.Cars.SingleOrDefaultAsync(x => x.Number == row.Number, ct);
            if (prior != null)
            {
                Console.WriteLine($"Preserved existing snapshot {row.Number}; review any differences manually.");
                skipped++;
                continue;
            }
            var c = new CorrectiveAction
            {
                Number = row.Number,
                Title = row.Title,
                Description = row.Description,
                Source = row.Source,
                Severity = Enum.Parse<Severity>(row.Severity),
                Plant = row.Plant,
                Line = row.Line,
                PartNumber = row.PartNumber,
                InitiatorId = mapping[row.Initiator].Id,
                OwnerId = Empty(row.Owner) ? null : mapping[row.Owner].Id,
                ApproverId = Empty(row.Approver) ? null : mapping[row.Approver].Id,
                DueDate = Empty(row.DueDate) ? null : DateOnly.Parse(row.DueDate, CultureInfo.InvariantCulture),
                Status = Enum.Parse<CarStatus>(row.Status),
                ContainmentAction = row.ContainmentAction,
                RootCause = row.RootCause,
                CorrectiveActionPlan = row.CorrectiveActionPlan,
                VerificationNotes = row.VerificationNotes,
                CancellationComment = row.CancellationComment,
                CreatedAtUtc = DateTimeOffset.Parse(row.CreatedAt, CultureInfo.InvariantCulture),
                ClosedAtUtc = Empty(row.ClosedAt) ? null : DateTimeOffset.Parse(row.ClosedAt, CultureInfo.InvariantCulture)
            };
            db.Cars.Add(c);
            db.History.Add(new()
            {
                CarId = c.Id,
                ActorId = mapping["bootstrap@acme.test"].Id,
                Action = "SeedImport",
                ChangeSetId = Guid.NewGuid(),
                OccurredAtUtc = clock.GetUtcNow(),
                NewValue = JsonSerializer.Serialize(c),
                Comment = "Imported supplied snapshot; no historical events inferred."
            });
            inserted++;
        }
        await db.SaveChangesAsync(ct);
        // Reconcile the allocator without ever moving it backwards on repeat imports.
        var max = await db.Cars.Select(x => x.Number).ToListAsync(ct);
        var high = max.Select(x => long.TryParse(x.Split('-').Last(), out var n) ? n : 0).DefaultIfEmpty(20).Max();
        var current = await db.Database.SqlQueryRaw<long>("SELECT CAST(current_value AS bigint) AS Value FROM sys.sequences WHERE name = 'CarNumbers'").ToListAsync(ct);
        if (current.Count == 1 && current[0] <= high)
        {
            var next = high + 1;
            await db.Database.ExecuteSqlRawAsync("DECLARE @sql nvarchar(200) = N'ALTER SEQUENCE CarNumbers RESTART WITH ' + CONVERT(nvarchar(30), @next); EXEC sys.sp_executesql @sql;", [new Microsoft.Data.SqlClient.SqlParameter("@next", next)], ct);
        }
        await tx.CommitAsync(ct);
        Console.WriteLine($"Seed import: {inserted} inserted, {skipped} preserved; no notifications generated.");
    }
    private static bool Empty(string? x) => string.IsNullOrWhiteSpace(x);
    private sealed class SeedRow
    {
        public string Number { get; set; } = ""; public string Title { get; set; } = ""; public string Description { get; set; } = ""; public string Source { get; set; } = "";
        public string Severity { get; set; } = ""; public string Plant { get; set; } = ""; public string Line { get; set; } = ""; public string PartNumber { get; set; } = "";
        public string Initiator { get; set; } = ""; public string Owner { get; set; } = ""; public string Approver { get; set; } = ""; public string DueDate { get; set; } = "";
        public string ContainmentAction { get; set; } = ""; public string RootCause { get; set; } = ""; public string CorrectiveActionPlan { get; set; } = ""; public string VerificationNotes { get; set; } = "";
        public string Status { get; set; } = ""; public string CreatedAt { get; set; } = ""; public string ClosedAt { get; set; } = ""; public string CancellationComment { get; set; } = "";
    }
}
