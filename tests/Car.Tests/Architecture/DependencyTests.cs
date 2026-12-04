using System.Reflection;
using Car.Domain;
using Xunit;
namespace Car.Tests.Architecture;

public class DependencyTests
{
    [Fact]
    public void Domain_has_no_outward_application_dependencies()
    {
        var references = typeof(CorrectiveAction).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(references, r => r.Name!.StartsWith("Car.") || r.Name.StartsWith("Microsoft.EntityFrameworkCore") || r.Name.StartsWith("Microsoft.AspNetCore"));
    }
    [Fact]
    public void Application_depends_only_on_Domain_and_platform_libraries()
    {
        var assembly = typeof(CarService).Assembly;
        Assert.Equal("Car.Application", assembly.GetName().Name);
        Assert.Equal(new[] { "Car.Domain" }, assembly.GetReferencedAssemblies().Where(r => r.Name!.StartsWith("Car.")).Select(r => r.Name).Order());
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name!.StartsWith("Microsoft.EntityFrameworkCore") || r.Name.StartsWith("Microsoft.AspNetCore") || r.Name.StartsWith("Azure."));
    }
    [Fact]
    public void Infrastructure_never_references_the_executable_host()
    {
        var assembly = typeof(CarDb).Assembly;
        Assert.Equal("Car.Infrastructure", assembly.GetName().Name);
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), r => r.Name == "Car.Api");
    }
    [Fact]
    public void Api_is_the_only_executable_backend_assembly()
    {
        Assert.NotNull(typeof(Program).Assembly.EntryPoint);
        Assert.Null(typeof(CarService).Assembly.EntryPoint);
        Assert.Null(typeof(CarDb).Assembly.EntryPoint);
        Assert.Null(typeof(CorrectiveAction).Assembly.EntryPoint);
    }
}
