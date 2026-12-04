namespace Car.Domain;

public sealed class CorrectiveAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Number { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Source { get; set; } = "";
    public Severity Severity
    {
        get; set;
    }
    public string Plant { get; set; } = "";
    public string? Line
    {
        get; set;
    }
    public string? PartNumber
    {
        get; set;
    }
    public string InitiatorId { get; set; } = "";
    public string? OwnerId
    {
        get; set;
    }
    public string? ApproverId
    {
        get; set;
    }
    public DateOnly? DueDate
    {
        get; set;
    }
    public string? ContainmentAction
    {
        get; set;
    }
    public string? RootCause
    {
        get; set;
    }
    public string? CorrectiveActionPlan
    {
        get; set;
    }
    public string? VerificationNotes
    {
        get; set;
    }
    public string? CancellationComment
    {
        get; set;
    }
    public CarStatus Status { get; set; } = CarStatus.Draft;
    public DateTimeOffset CreatedAtUtc
    {
        get; set;
    }
    public DateTimeOffset? ClosedAtUtc
    {
        get; set;
    }
    public byte[] RowVersion { get; set; } = [];
    public bool Final => Status is CarStatus.Closed or CarStatus.Cancelled;
}
