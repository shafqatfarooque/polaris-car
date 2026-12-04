using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public sealed class ReassignInput
{
    [Required] public string RowVersion { get; set; } = "";
    [Required] public string OwnerId { get; set; } = "";
}
