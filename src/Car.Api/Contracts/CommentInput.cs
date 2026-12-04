using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api.Contracts;

public sealed class CommentInput
{
    [Required] public string RowVersion { get; set; } = "";
    [Required, MaxLength(4000)] public string Comment { get; set; } = "";
}
