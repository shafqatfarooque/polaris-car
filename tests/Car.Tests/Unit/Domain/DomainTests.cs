using Car.Domain;
using Xunit;
namespace Car.Tests;

public class WorkflowTests
{
    private static CorrectiveAction Complete(CarStatus status) => new() { Status = status, InitiatorId = "creator", OwnerId = "owner", ApproverId = "approver", Title = "Synthetic defect", Description = "Synthetic description", Plant = "Acme Rockets - Plant 1", Source = "Internal Audit", DueDate = new(2026, 12, 4), ContainmentAction = "Hold batch", RootCause = "Calibration", CorrectiveActionPlan = "Recalibrate", VerificationNotes = "Checks pass" };
    public static IEnumerable<object[]> Matrix()
    {
        foreach (var from in Enum.GetValues<CarStatus>())
            foreach (var to in Enum.GetValues<CarStatus>())
                yield return [from, to];
    }
    [Theory, MemberData(nameof(Matrix))]
    public void FR10_All_transition_pairs_match_contract(CarStatus from, CarStatus to)
    {
        var allowed = new HashSet<(CarStatus, CarStatus)> { (CarStatus.Draft, CarStatus.Open), (CarStatus.Open, CarStatus.Containment), (CarStatus.Containment, CarStatus.RootCauseAnalysis), (CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction), (CarStatus.CorrectiveAction, CarStatus.Verification), (CarStatus.Verification, CarStatus.Closed), (CarStatus.Verification, CarStatus.CorrectiveAction) };
        bool expected = allowed.Contains((from, to)) || from is not (CarStatus.Closed or CarStatus.Cancelled) && to == CarStatus.Cancelled;
        var actor = new Actor(from == CarStatus.Draft ? "creator" : "owner", CarRoles.All);
        Assert.Equal(expected, CarWorkflow.Check(Complete(from), to, actor, new(2026, 12, 4), "Reason").Allowed);
    }
    [Theory]
    [InlineData(CarStatus.Open, CarStatus.Containment)]
    [InlineData(CarStatus.Containment, CarStatus.RootCauseAnalysis)]
    [InlineData(CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction)]
    [InlineData(CarStatus.CorrectiveAction, CarStatus.Verification)]
    public void US03_Unassigned_owner_denied(CarStatus from, CarStatus to) => Assert.Equal(403, CarWorkflow.Check(Complete(from), to, new("other", [CarRoles.Owner]), new(2026, 12, 4), null).Status);
    [Fact]
    public void Roles_do_not_grant_implicit_creation()
    {
        Assert.True(new Actor("initiator", [CarRoles.Initiator]).Initiates);
        Assert.False(new Actor("owner", [CarRoles.Owner]).Initiates);
        Assert.False(new Actor("approver", [CarRoles.Approver]).Initiates);
        Assert.True(new Actor("owner", [CarRoles.Owner]).HasRole);
        Assert.Equal(20L * 1024 * 1024, EvidenceRules.MaximumBytes);
    }
    [Fact] public void US02_Only_creator_opens() => Assert.Equal(403, CarWorkflow.Check(Complete(CarStatus.Draft), CarStatus.Open, new("other", CarRoles.All), new(2026, 12, 4), null).Status);
    [Fact]
    public void US02_Today_allowed_yesterday_rejected()
    {
        var c = Complete(CarStatus.Draft);
        var actor = new Actor("creator", [CarRoles.Initiator]);
        Assert.True(CarWorkflow.Check(c, CarStatus.Open, actor, new(2026, 12, 4), null).Allowed);
        c.DueDate = new(2026, 12, 3);
        Assert.False(CarWorkflow.Check(c, CarStatus.Open, actor, new(2026, 12, 4), null).Allowed);
    }
    [Fact] public void US04_Owner_cannot_close() => Assert.Equal(403, CarWorkflow.Check(Complete(CarStatus.Verification), CarStatus.Closed, new("owner", [CarRoles.Owner]), new(2026, 12, 4), null).Status);
    [Theory]
    [InlineData(CarStatus.Open, CarStatus.Containment)]
    [InlineData(CarStatus.Containment, CarStatus.RootCauseAnalysis)]
    [InlineData(CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction)]
    [InlineData(CarStatus.CorrectiveAction, CarStatus.Verification)]
    public void Design_Unassigned_approver_cannot_bypass_owner_check(CarStatus from, CarStatus to) => Assert.Equal(403, CarWorkflow.Check(Complete(from), to, new("approver", [CarRoles.Approver]), new(2026, 12, 4), null).Status);
    [Fact] public void Design_Assigned_approver_inherits_owner_capability() => Assert.True(CarWorkflow.Check(Complete(CarStatus.Containment), CarStatus.RootCauseAnalysis, new("owner", [CarRoles.Approver]), new(2026, 12, 4), null).Allowed);
    [Fact]
    public void Design_Work_fields_follow_owner_and_verification_permissions()
    {
        var c = Complete(CarStatus.Containment);
        Assert.False(CarWorkflow.CanWork(c, new("approver", [CarRoles.Approver])));
        Assert.True(CarWorkflow.CanWork(c, new("owner", [CarRoles.Approver])));
        c.Status = CarStatus.Verification;
        Assert.True(CarWorkflow.CanWork(c, new("approver", [CarRoles.Approver])));
        Assert.False(CarWorkflow.CanWork(c, new("owner", [CarRoles.Owner])));
    }
    [Theory]
    [InlineData(CarStatus.Containment, CarStatus.RootCauseAnalysis)]
    [InlineData(CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction)]
    [InlineData(CarStatus.CorrectiveAction, CarStatus.Verification)]
    [InlineData(CarStatus.Verification, CarStatus.Closed)]
    public void FR10_Missing_stage_fields_denied(CarStatus from, CarStatus to)
    {
        var c = Complete(from);
        c.ContainmentAction = c.RootCause = c.CorrectiveActionPlan = c.VerificationNotes = " ";
        Assert.False(CarWorkflow.Check(c, to, new("owner", CarRoles.All), new(2026, 12, 4), null).Allowed);
    }
    [Fact]
    public void FR12_Reject_and_cancel_require_reason()
    {
        var c = Complete(CarStatus.Verification);
        foreach (var next in new[] { CarStatus.Cancelled, CarStatus.CorrectiveAction })
            Assert.False(CarWorkflow.Check(c, next, new("approver", [CarRoles.Approver]), new(2026, 12, 4), " ").Allowed);
    }
    [Fact] public void NFR01_No_role_cannot_act() => Assert.Equal(403, CarWorkflow.Check(Complete(CarStatus.Draft), CarStatus.Open, new("creator", []), new(2026, 12, 4), null).Status);
    [Fact]
    public void FR55_Final_attachments_are_readonly()
    {
        foreach (var status in new[] { CarStatus.Closed, CarStatus.Cancelled })
        {
            var c = Complete(status);
            var actor = new Actor("creator", CarRoles.All);
            Assert.False(CarWorkflow.CanUpload(c, actor));
            Assert.False(CarWorkflow.CanRemove(c, actor, "creator"));
        }
    }
    [Fact]
    public void FR50_Only_resource_participants_upload()
    {
        var c = Complete(CarStatus.Open);
        Assert.False(CarWorkflow.CanUpload(c, new("other", [CarRoles.Owner])));
        Assert.True(CarWorkflow.CanUpload(c, new("owner", [CarRoles.Owner])));
    }
}
public class NotificationTests
{
    private static CorrectiveAction Car() => new() { OwnerId = "owner", ApproverId = "approver", InitiatorId = "creator", Severity = Severity.Critical };
    [Theory]
    [InlineData("Opened", "owner,approver", true)]
    [InlineData("Verification", "approver", false)]
    [InlineData("Rejected", "owner", false)]
    [InlineData("Closed", "creator,owner", true)]
    [InlineData("Cancelled", "creator,owner", true)]
    [InlineData("Reassigned", "owner", false)]
    [InlineData("DueSoon", "owner", false)]
    [InlineData("Overdue", "owner,approver", false)]
    public void FR40_Event_recipients(string ev, string expected, bool teams)
    {
        var targets = NotificationRules.ForEvent(Car(), ev);
        Assert.Equal(expected.Split(',').Order(), targets.Where(x => x.Channel == "Email").Select(x => x.Recipient).Order());
        Assert.Equal(teams, targets.Any(x => x.Channel == "Teams"));
    }
    [Fact]
    public void FR45_Same_person_gets_one_logical_email()
    {
        var c = Car();
        c.ApproverId = c.OwnerId;
        Assert.Single(NotificationRules.ForEvent(c, "Opened"), x => x.Channel == "Email");
    }
    [Fact]
    public void FR44_Payload_excludes_long_text()
    {
        var names = typeof(NotificationPayload).GetProperties().Select(x => x.Name).ToArray();
        Assert.DoesNotContain("Description", names);
        Assert.DoesNotContain("RootCause", names);
        Assert.DoesNotContain("Comment", names);
        Assert.DoesNotContain("Attachment", names);
    }
    [Fact] public void FR46_Missing_redirect_fails_closed() => Assert.Throws<InvalidOperationException>(() => NotificationSafety.TestDestination(null));
    [Fact] public void FR46_Test_destination_replaces_real_target() => Assert.Equal("test@acme.test", NotificationSafety.TestDestination("test@acme.test"));
}
public class EvidenceTests
{
    [Theory]
    [InlineData("malware.exe")]
    [InlineData("fake.pdf")]
    [InlineData("fake.jpg")]
    [InlineData("fake.png")]
    [InlineData("fake.docx")]
    [InlineData("fake.heic")]
    public async Task FR51_Renamed_or_disallowed_content_rejected(string name)
    {
        using var bytes = new MemoryStream("MZ executable content, not a valid document"u8.ToArray());
        await Assert.ThrowsAsync<InvalidDataException>(() => EvidenceRules.ValidateAsync(name, bytes.Length, bytes));
    }
    [Fact]
    public async Task FR50_Over_limit_rejected()
    {
        using var input = new MemoryStream();
        await Assert.ThrowsAsync<InvalidDataException>(() => EvidenceRules.ValidateAsync("data.csv", EvidenceRules.MaximumBytes + 1, input));
    }
    [Fact]
    public async Task FR51_Synthetic_csv_accepted()
    {
        using var input = new MemoryStream("part,quantity\nAR-1001,2\n"u8.ToArray());
        Assert.Equal("text/csv", await EvidenceRules.ValidateAsync("evidence.csv", input.Length, input));
    }
    [Fact]
    public async Task FR51_Binary_csv_rejected()
    {
        using var input = new MemoryStream(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 0, 1, 2, 3, 4, 5, 6 });
        await Assert.ThrowsAsync<InvalidDataException>(() => EvidenceRules.ValidateAsync("fake.csv", input.Length, input));
    }
}

