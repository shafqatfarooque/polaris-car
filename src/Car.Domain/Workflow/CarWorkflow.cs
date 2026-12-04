namespace Car.Domain;

public static class CarWorkflow
{
    public static RuleResult Check(CorrectiveAction car, CarStatus next, Actor actor, DateOnly today, string? comment)
    {
        if (!actor.HasRole)
            return RuleResult.Deny("A CAR role is required.");
        if (car.Final)
            return RuleResult.Invalid("Closed and Cancelled are final.");
        if (next == CarStatus.Cancelled)
            return !actor.Approves ? RuleResult.Deny("Approver required.") : string.IsNullOrWhiteSpace(comment)
                ? RuleResult.Invalid("Cancellation requires a comment.") : RuleResult.Yes;
        if (car.Status == CarStatus.Verification && next is CarStatus.Closed or CarStatus.CorrectiveAction)
        {
            if (!actor.Approves)
                return RuleResult.Deny("Approver required.");
            return next == CarStatus.Closed
                ? Need(car.VerificationNotes, "Verification notes are required.")
                : Need(comment, "Rejection requires a comment.");
        }
        if (car.Status == CarStatus.Draft && next == CarStatus.Open)
        {
            if (!actor.Initiates || actor.Id != car.InitiatorId)
                return RuleResult.Deny("Only the creator can open a Draft.");
            if (string.IsNullOrWhiteSpace(car.Title) || string.IsNullOrWhiteSpace(car.Description) ||
                string.IsNullOrWhiteSpace(car.Plant) || !CarSources.All.Contains(car.Source) ||
                string.IsNullOrWhiteSpace(car.OwnerId) || string.IsNullOrWhiteSpace(car.ApproverId) || car.DueDate is null)
                return RuleResult.Invalid("Complete the required fields, owner, approver and due date.");
            return car.DueDate < today ? RuleResult.Invalid("Due date must be today or later when opening.") : RuleResult.Yes;
        }
        bool validPair = (car.Status, next) is (CarStatus.Open, CarStatus.Containment) or
            (CarStatus.Containment, CarStatus.RootCauseAnalysis) or (CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction) or
            (CarStatus.CorrectiveAction, CarStatus.Verification);
        if (!validPair)
            return RuleResult.Invalid("This transition is not permitted.");
        if (!actor.Owns || actor.Id != car.OwnerId)
            return RuleResult.Deny("Assigned owner required.");
        return car.Status switch
        {
            CarStatus.Containment => Need(car.ContainmentAction, "Containment action is required."),
            CarStatus.RootCauseAnalysis => Need(car.RootCause, "Root cause is required."),
            CarStatus.CorrectiveAction => Need(car.CorrectiveActionPlan, "Corrective action plan is required."),
            _ => RuleResult.Yes
        };
    }
    public static CarStatus[] Allowed(CorrectiveAction car, Actor actor, DateOnly today) =>
        Enum.GetValues<CarStatus>().Where(next => Check(car, next, actor, today, "Reason supplied").Allowed).ToArray();
    private static RuleResult Need(string? value, string error) => string.IsNullOrWhiteSpace(value) ? RuleResult.Invalid(error) : RuleResult.Yes;
    public static bool CanWork(CorrectiveAction car, Actor actor) => car.Status switch
    {
        CarStatus.Containment or CarStatus.RootCauseAnalysis or CarStatus.CorrectiveAction => actor.Owns && car.OwnerId == actor.Id,
        CarStatus.Verification => actor.Approves,
        _ => false
    };
    public static bool CanUpload(CorrectiveAction car, Actor actor) => actor.HasRole && !car.Final &&
        (actor.Approves || actor.Id == car.InitiatorId || actor.Id == car.OwnerId);
    public static bool CanRemove(CorrectiveAction car, Actor actor, string uploaderId) => actor.HasRole && !car.Final && (actor.Approves || actor.Id == uploaderId);
}
