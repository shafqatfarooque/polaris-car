using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public sealed class TransitionInput
{
    [Required] public string RowVersion { get; set; } = "";
    [EnumDataType(typeof(CarStatus))]
    public CarStatus ToStatus
    {
        get; set;
    }
    [MaxLength(4000)]
    public string? Comment
    {
        get; set;
    }
}
