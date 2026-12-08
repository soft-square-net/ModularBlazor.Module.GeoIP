using System.Net;
using System.Net.Sockets;
using MaxMind.Db;
using soft.square.net.WebApi.Modules.GeoIP.Core.Countries;
using soft.square.net.WebApi.Modules.GeoIP.Core.Locations;

namespace soft.square.net.WebApi.Modules.GeoIP.Infrastructure.Resolvers;

/// <summary>
/// Reads a MaxMind-format database (<c>.mmdb</c>): DB-IP Lite (country or city), MaxMind GeoLite2 or GeoIP2 (Country or
/// City). They share the GeoIP2 record layout (<c>country.iso_code</c>, <c>registered_country</c>, <c>continent.code</c>,
/// <c>subdivisions[0].iso_code</c>, <c>city.names.en</c>), which is all this reads. Records are decoded into plain
/// dictionaries (no model types of the module enter MaxMind.Db's caches, so the module can unload); the reader is
/// disposed with the module's container.
/// </summary>
public sealed class MmdbGeoIpResolver : IGeoIpResolver, IDisposable
{
    private readonly Reader _reader;

    public MmdbGeoIpResolver(Reader reader)
    {
        _reader = reader;
        var metadata = reader.Metadata;
        Database = new GeoDatabaseInfo(true, metadata.DatabaseType, (object)metadata.BuildDate switch
        {
            DateTimeOffset at => at,
            DateTime at => new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)),
            _ => null
        });
        _ipv4Only = metadata.IPVersion == 4;
    }

    private readonly bool _ipv4Only;

    /// <summary>Opens the file memory-mapped (shared through the OS file cache, not copied into the heap).</summary>
    public static MmdbGeoIpResolver Open(string path) => new(new Reader(path, FileAccessMode.MemoryMapped));

    public GeoDatabaseInfo Database { get; }

    public GeoLocation Resolve(IPAddress address)
    {
        address = IpAddresses.Normalize(address);
        if (!IpAddresses.IsPublic(address)) return GeoLocation.Unknown;
        if (_ipv4Only && address.AddressFamily == AddressFamily.InterNetworkV6) return GeoLocation.Unknown;

        Dictionary<string, object>? record;
        try
        {
            record = _reader.Find<Dictionary<string, object>>(address);
        }
        catch (Exception e) when (e is InvalidDatabaseException or ArgumentException or InvalidOperationException)
        {
            return GeoLocation.Unknown; // a damaged file or an address it can't take: unknown, never an error for the caller
        }
        return record is null ? GeoLocation.Unknown : FromRecord(record, Database.Type);
    }

    internal static GeoLocation FromRecord(IDictionary<string, object> record, string? source)
    {
        var code = Text(Map(record, "country"), "iso_code") ?? Text(Map(record, "registered_country"), "iso_code");
        var country = IsoCountries.Find(code); // only real ISO 3166-1 codes (not ZZ, EU, AP)
        if (country is null) return GeoLocation.Unknown;

        var city = Text(Map(Map(record, "city"), "names"), "en");
        string? subdivision = null;
        if (record.TryGetValue("subdivisions", out var subdivisions) && subdivisions is System.Collections.IList { Count: > 0 } list)
            subdivision = Text(list[0] as IDictionary<string, object>, "iso_code");

        return new GeoLocation(country.Code, string.IsNullOrEmpty(city) ? GeoPrecision.Country : GeoPrecision.City)
        {
            ContinentCode = Text(Map(record, "continent"), "code"),
            SubdivisionCode = subdivision,
            City = string.IsNullOrEmpty(city) ? null : city,
            Source = source
        };
    }

    private static IDictionary<string, object>? Map(IDictionary<string, object>? map, string key) =>
        map is not null && map.TryGetValue(key, out var value) ? value as IDictionary<string, object> : null;

    private static string? Text(IDictionary<string, object>? map, string key) =>
        map is not null && map.TryGetValue(key, out var value) ? value as string : null;

    public void Dispose() => _reader.Dispose();
}
