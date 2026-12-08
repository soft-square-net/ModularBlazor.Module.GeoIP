using System.Net;
using soft.square.net.WebApi.Modules.GeoIP.Core.Locations;

namespace soft.square.net.WebApi.Modules.GeoIP.Infrastructure.Resolvers;

/// <summary>No database: every address is unknown. The module runs, its lookup works, and nothing is guessed.</summary>
public sealed class NullGeoIpResolver : IGeoIpResolver
{
    public static NullGeoIpResolver Instance { get; } = new();

    public GeoDatabaseInfo Database => GeoDatabaseInfo.None;

    public GeoLocation Resolve(IPAddress address) => GeoLocation.Unknown;
}
