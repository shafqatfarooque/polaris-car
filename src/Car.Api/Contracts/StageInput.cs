using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public sealed class StageInput
{
    [Required] public string RowVersion { get; set; } = "";
    [MaxLength(4000)]
    public string? ContainmentAction
    {
        get; set;
    }
    [MaxLength(4000)]
    public string? RootCause
    {
        get; set;
    }
    [MaxLength(4000)]
    public string? CorrectiveActionPlan
    {
        get; set;
    }
    [MaxLength(4000)]
    public string? VerificationNotes
    {
        get; set;
    }
}
