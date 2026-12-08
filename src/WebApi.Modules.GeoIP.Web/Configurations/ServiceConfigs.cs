using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure;
using soft.square.net.WebApi.Modules.GeoIP.UseCases;

namespace soft.square.net.WebApi.Modules.GeoIP.Web.Configurations;

public static class ServiceConfigs
{
    /// <summary>Everything the module registers, in the module's own container (never the host's): settings, the resolver and the mediator.</summary>
    public static IServiceCollection AddServiceConfigs(this IServiceCollection services, IConfiguration settings)
    {
        services.Configure<GeoIpOptions>(settings.GetSection("GeoIP"));
        services.AddInfrastructureServices();
        services.AddMediatorSourceGen();
        return services;
    }
}
