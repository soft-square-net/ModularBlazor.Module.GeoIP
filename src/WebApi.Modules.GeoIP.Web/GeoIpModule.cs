using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using soft.square.net.WebApi.Modules.GeoIP.Web.Configurations;

namespace soft.square.net.WebApi.Modules.GeoIP.Web;

/// <summary>
/// The module: its manifest (id, name, version, route prefix, default settings, permissions) and its services.
/// Id <c>geoip</c>; route prefix <c>geo</c>, so its endpoints are under <c>/api/geo</c> and its lookups are
/// <c>geo.{name}</c>. No database of its own.
/// </summary>
public sealed class GeoIpModule : IRuntimeModule
{
    public const string Id = "geoip";
    public const string RoutePrefix = "geo";

    public ModuleManifest Manifest { get; } = new(Id, "GeoIP", "0.1.0", RoutePrefix)
    {
        Description = "IP address to country (and city) from a MaxMind-format database, and the countries lookup (geo.countries).",
        Permissions = GeoIpPermissions.All
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
