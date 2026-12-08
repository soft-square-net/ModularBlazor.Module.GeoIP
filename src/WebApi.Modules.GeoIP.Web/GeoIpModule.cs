using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using soft.square.net.WebApi.Modules.GeoIP.Web.Configurations;

namespace soft.square.net.WebApi.Modules.GeoIP.Web;

/// <summary>
/// The module: its manifest (id, name, version, route prefix, default settings, permissions) and its services.
/// Id <c>geoip</c>; route prefix <c>geo</c>, so its endpoints are under <c>/api/geo</c> and its lookups are
/// <c>geo.{name}</c> (<c>geo.countries</c>). No database: the IP database is a file named by <c>GeoIP:DatabasePath</c>.
/// </summary>
public sealed class GeoIpModule : IRuntimeModule
{
    public const string Id = "geoip";
    public const string RoutePrefix = "geo";

    public ModuleManifest Manifest { get; } = new(Id, "GeoIP", "0.1.0", RoutePrefix)
    {
        Description = "IP address to country (and city) from a MaxMind-format database, and the countries lookup (geo.countries).",
        DefaultSettings = new Dictionary<string, string?>
        {
            // Empty: every address is unknown until an operator downloads a database (docs/design.md) and names it here.
            ["GeoIP:DatabasePath"] = ""
        },
        Permissions = GeoIpPermissions.All
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
