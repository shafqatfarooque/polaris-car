using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace Car.Api.Infrastructure.Persistence;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<CarDb>
{
    public CarDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<CarDb>().UseSqlServer("Server=.\\SQLEXPRESS;Database=PolarisCar;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;").Options);
}
