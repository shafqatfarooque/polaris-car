using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public class CarInputBase
{
    [Required] public string RowVersion { get; set; } = "";
    [Required] public CarInput Fields { get; set; } = new();
}
