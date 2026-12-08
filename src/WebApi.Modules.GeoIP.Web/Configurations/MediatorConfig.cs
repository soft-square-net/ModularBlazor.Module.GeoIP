using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Modules.GeoIP.UseCases.Behaviors;
using soft.square.net.WebApi.Modules.GeoIP.UseCases.Locate;

namespace soft.square.net.WebApi.Modules.GeoIP.Web.Configurations;

public static class MediatorConfig
{
    /// <summary>
    /// The module's mediator. Mediator's source generator writes the handler table into this assembly at compile time
    /// (no reflection, no static caches outside the module), and AddMediator registers it in the module's container,
    /// so it unloads with the module.
    /// </summary>
    public static IServiceCollection AddMediatorSourceGen(this IServiceCollection services)
    {
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;

            // One type from each assembly that holds handlers.
            options.Assemblies =
            [
                typeof(LocateAddressQuery)   // UseCases
            ];

            options.PipelineBehaviors =
            [
                typeof(LoggingBehavior<,>)
            ];
        });
        return services;
    }
}
