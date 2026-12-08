namespace soft.square.net.WebApi.Modules.GeoIP.Core.Locations;

/// <summary>How much of a location the database knew.</summary>
public enum GeoPrecision
{
    /// <summary>Nothing: no database, a private or reserved address, or an address the database does not list.</summary>
    None,
    Country,
    City
}

/// <summary>
/// Where an IP address is, as far as the database knows. Never the address itself: callers keep the result, not the IP.
/// </summary>
/// <param name="CountryCode">ISO 3166-1 alpha-2 (<c>EG</c>), the key of the <c>geo.countries</c> lookup; null when unknown.</param>
public sealed record GeoLocation(string? CountryCode, GeoPrecision Precision)
{
    public static GeoLocation Unknown { get; } = new(null, GeoPrecision.None);

    /// <summary>The continent code (<c>AF</c>, <c>AS</c>, <c>EU</c>, ...), when the database has it.</summary>
    public string? ContinentCode { get; init; }

    /// <summary>The first subdivision's ISO 3166-2 code without the country (<c>C</c> for Cairo), when the database has it.</summary>
    public string? SubdivisionCode { get; init; }

    /// <summary>The city's English name (the free databases carry no Arabic city names), when the database has it.</summary>
    public string? City { get; init; }

    /// <summary>The database that answered (its <c>database_type</c>, e.g. <c>DBIP-Country-Lite</c>); null when none did.</summary>
    public string? Source { get; init; }

    public bool IsKnown => CountryCode is not null;
}

/// <summary>The database a resolver reads, for the status of the module.</summary>
/// <param name="Loaded">False: no database is configured or it could not be opened; every address is unknown.</param>
public sealed record GeoDatabaseInfo(bool Loaded, string? Type = null, DateTimeOffset? BuildDate = null)
{
    public static GeoDatabaseInfo None { get; } = new(false);
}
