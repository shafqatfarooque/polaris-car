using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public sealed class CarInput
{
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(4000)] public string Description { get; set; } = "";
    [Required, MaxLength(50)] public string Source { get; set; } = "Internal Audit";
    [EnumDataType(typeof(Severity))] public Severity Severity { get; set; } = Severity.Medium;
    [Required, MaxLength(150)] public string Plant { get; set; } = "Acme Rockets - Plant 1";
    [MaxLength(100)]
    public string? Line
    {
        get; set;
    }
    [MaxLength(100)]
    public string? PartNumber
    {
        get; set;
    }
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
}
