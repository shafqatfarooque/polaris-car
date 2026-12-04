namespace Car.Application.Features.Cars.Ports;

public interface IRoleDirectory
{
    Task<IReadOnlyCollection<string>?> RolesForAsync(string userId);
}
