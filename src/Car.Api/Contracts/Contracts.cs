using System.ComponentModel.DataAnnotations;
using Car.Domain;
namespace Car.Api;
public sealed class LoginInput
{
 [Required,MaxLength(256)] public string Username {get;set;}="";
 [Required,MaxLength(256)] public string Password {get;set;}="";
}
public sealed class CarInput
{
 [Required,MaxLength(200)] public string Title {get;set;}="";
 [Required,MaxLength(4000)] public string Description {get;set;}="";
 [Required,MaxLength(50)] public string Source {get;set;}="Internal Audit";
 [EnumDataType(typeof(Severity))] public Severity Severity {get;set;}=Severity.Medium;
 [Required,MaxLength(150)] public string Plant {get;set;}="Acme Rockets - Plant 1";
 [MaxLength(100)] public string? Line {get;set;} [MaxLength(100)] public string? PartNumber {get;set;}
 public string? OwnerId {get;set;} public string? ApproverId {get;set;}public DateOnly? DueDate {get;set;}
}
public sealed class StageInput
{
 [Required] public string RowVersion {get;set;}="";
 [MaxLength(4000)] public string? ContainmentAction {get;set;}[MaxLength(4000)] public string? RootCause {get;set;}
 [MaxLength(4000)] public string? CorrectiveActionPlan {get;set;}[MaxLength(4000)] public string? VerificationNotes {get;set;}
}
public sealed class TransitionInput
{
 [Required] public string RowVersion {get;set;}="";
 [EnumDataType(typeof(CarStatus))] public CarStatus ToStatus {get;set;}
 [MaxLength(4000)] public string? Comment {get;set;}
}
public sealed class DraftInput : CarInputBase { }
public class CarInputBase
{
 [Required] public string RowVersion {get;set;}="";
 [Required] public CarInput Fields {get;set;}=new();
}
public sealed class ReassignInput
{
 [Required] public string RowVersion {get;set;}="";
 [Required] public string OwnerId {get;set;}="";
}
public sealed class CommentInput
{
 [Required] public string RowVersion {get;set;}="";
 [Required,MaxLength(4000)] public string Comment {get;set;}="";
}
