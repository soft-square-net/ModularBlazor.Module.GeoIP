using Microsoft.Extensions.DependencyInjection;

namespace soft.square.net.WebApi.Modules.GeoIP.Infrastructure;

public static class InfrastructureServiceExtensions
{
    /// <summary>The module's infrastructure services, in the module's own container.</summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services) => services;
}
