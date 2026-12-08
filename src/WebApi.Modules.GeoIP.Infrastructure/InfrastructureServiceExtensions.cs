using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Modules.GeoIP.Core.Locations;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure.Resolvers;
using soft.square.net.WebApi.Modules.GeoIP.UseCases;

namespace soft.square.net.WebApi.Modules.GeoIP.Infrastructure;

public static class InfrastructureServiceExtensions
{
    /// <summary>
    /// The resolver, in the module's own container: one per module copy, so the database file is opened once when the
    /// module loads and closed when it unloads (the container disposes the singleton). A missing or unreadable file is
    /// logged and every address is unknown; the module still runs.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddSingleton<IGeoIpResolver>(sp =>
            CreateResolver(sp.GetRequiredService<IOptions<GeoIpOptions>>().Value, sp.GetRequiredService<ILoggerFactory>()));
        return services;
    }

    /// <summary>The MMDB resolver for <see cref="GeoIpOptions.DatabasePath"/>, or the null resolver.</summary>
    public static IGeoIpResolver CreateResolver(GeoIpOptions options, ILoggerFactory loggers)
    {
        // ILoggerFactory, not ILogger<T>: a logger of a module type would be cached by the host and pin the module.
        var log = loggers.CreateLogger("soft.square.net.WebApi.Modules.GeoIP.Infrastructure");
        var path = options.DatabasePath?.Trim();
        if (string.IsNullOrEmpty(path))
        {
            log.LogInformation("GeoIP: no database is configured (GeoIP:DatabasePath); every address is unknown.");
            return NullGeoIpResolver.Instance;
        }
        if (!File.Exists(path))
        {
            log.LogWarning("GeoIP: the database {Path} does not exist; every address is unknown.", path);
            return NullGeoIpResolver.Instance;
        }
        try
        {
            var resolver = MmdbGeoIpResolver.Open(path);
            log.LogInformation("GeoIP: database {Type} built {Built:yyyy-MM-dd} opened.", resolver.Database.Type, resolver.Database.BuildDate);
            return resolver;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or MaxMind.Db.InvalidDatabaseException)
        {
            log.LogWarning(e, "GeoIP: the database {Path} could not be opened; every address is unknown.", path);
            return NullGeoIpResolver.Instance;
        }
    }
}
