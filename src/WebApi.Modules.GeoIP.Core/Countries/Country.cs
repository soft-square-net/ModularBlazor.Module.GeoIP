namespace soft.square.net.WebApi.Modules.GeoIP.Core.Countries;

/// <summary>A country or territory of ISO 3166-1, with its names in Arabic (the default language) and English.</summary>
/// <param name="Code">Alpha-2, upper case (<c>EG</c>): the key the <c>geo.countries</c> lookup stores.</param>
/// <param name="Alpha3">Alpha-3 (<c>EGY</c>).</param>
/// <param name="Numeric">Numeric, three digits (<c>818</c>).</param>
public sealed record Country(string Code, string Alpha3, string Numeric, string NameEn, string NameAr)
{
    /// <summary>The name in <paramref name="language"/> ("en" or "ar"); Arabic for any other language.</summary>
    public string Name(string? language) => string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? NameEn : NameAr;
}
