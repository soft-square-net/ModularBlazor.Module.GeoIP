using System.Net;

namespace soft.square.net.WebApi.Modules.GeoIP.Core.Locations;

/// <summary>
/// Resolves an IP address to a location. Implementations never throw for an address: what they can't place is
/// <see cref="GeoLocation.Unknown"/> (so is a private, loopback or reserved address, without a lookup). Thread-safe; one
/// per module copy (a singleton in the module's container, disposed when the module unloads).
/// </summary>
public interface IGeoIpResolver
{
    GeoDatabaseInfo Database { get; }

    GeoLocation Resolve(IPAddress address);
}
