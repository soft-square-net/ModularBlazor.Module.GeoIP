using System.Globalization;
using System.Net;

namespace soft.square.net.WebApi.Modules.GeoIP.UseCases.Locate;

/// <summary>Where an address is, with the country's names. Never the address: the caller already has it.</summary>
/// <param name="CountryCode">ISO 3166-1 alpha-2, the key of the <c>geo.countries</c> lookup; null when unknown.</param>
/// <param name="CountryName">In the request's language: English for "en", Arabic (the default) otherwise.</param>
/// <param name="Precision"><c>None</c>, <c>Country</c> or <c>City</c>.</param>
/// <param name="City">English: the free databases carry no Arabic city names.</param>
/// <param name="Source">The database's type (<c>DBIP-Country-Lite</c>), for attribution; null when none answered.</param>
public sealed record GeoLocationDto(
    string? CountryCode,
    string? CountryName,
    string? CountryNameAr,
    string? CountryNameEn,
    string? ContinentCode,
    string? SubdivisionCode,
    string? City,
    string Precision,
    string? Source)
{
    public static GeoLocationDto From(GeoLocation location, string? language)
    {
        var country = IsoCountries.Find(location.CountryCode);
        return new GeoLocationDto(country?.Code, country?.Name(language), country?.NameAr, country?.NameEn,
            location.ContinentCode, location.SubdivisionCode, location.City, location.Precision.ToString(), location.Source);
    }

    /// <summary>Resolves <paramref name="address"/> and describes it in the request's language.</summary>
    public static GeoLocationDto Locate(IGeoIpResolver resolver, IPAddress address) => From(resolver.Resolve(address), RequestLanguage);

    /// <summary>The request's UI language ("ar", "en", ...), which the platform sets from the request.</summary>
    public static string RequestLanguage => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
}

/// <summary>Locates <c>Address</c> (IPv4 or IPv6 text). An address the database can't place is a success with Precision <c>None</c>.</summary>
public sealed record LocateAddressQuery(string? Address) : IQuery<Result<GeoLocationDto>>;

/// <summary>Locates the caller's own address, as the platform's forwarded-headers setup reports it (null: unknown).</summary>
public sealed record LocateCallerQuery(IPAddress? Address) : IQuery<Result<GeoLocationDto>>;

/// <summary>Handles <see cref="LocateAddressQuery"/>.</summary>
public sealed class LocateAddressHandler(IGeoIpResolver resolver) : IQueryHandler<LocateAddressQuery, Result<GeoLocationDto>>
{
    public ValueTask<Result<GeoLocationDto>> Handle(LocateAddressQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Address) || !IPAddress.TryParse(query.Address.Trim(), out var address))
            return ValueTask.FromResult(Result<GeoLocationDto>.Invalid(new ValidationError("ip", "Not an IPv4 or IPv6 address.")));
        return ValueTask.FromResult(Result<GeoLocationDto>.Success(GeoLocationDto.Locate(resolver, address)));
    }
}

/// <summary>Handles <see cref="LocateCallerQuery"/>.</summary>
public sealed class LocateCallerHandler(IGeoIpResolver resolver) : IQueryHandler<LocateCallerQuery, Result<GeoLocationDto>>
{
    public ValueTask<Result<GeoLocationDto>> Handle(LocateCallerQuery query, CancellationToken ct) =>
        ValueTask.FromResult(Result<GeoLocationDto>.Success(query.Address is null
            ? GeoLocationDto.From(GeoLocation.Unknown, GeoLocationDto.RequestLanguage)
            : GeoLocationDto.Locate(resolver, query.Address)));
}
