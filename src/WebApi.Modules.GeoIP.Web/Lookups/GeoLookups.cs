using soft.square.net.WebApi.Contracts.Lookups;
using soft.square.net.WebApi.Modules.GeoIP.Core.Countries;

namespace soft.square.net.WebApi.Modules.GeoIP.Web.Lookups;

/// <summary>
/// The module's lookups (<c>GET /api/geo/lookups/{name}</c>, mapped by the host; any signed-in user).
/// <list type="bullet">
/// <item><c>geo.countries</c>: the 249 ISO 3166-1 countries and territories. Key = alpha-2 code (<c>EG</c>), text =
/// the Arabic name, or the English one for an English request. Search: either name, the alpha-2 or alpha-3 code.
/// Columns: alpha-3, numeric code and both names. No permission: a public, non-personal list. In memory, from
/// <see cref="IsoCountries"/> (the engine runs a non-EF source with LINQ to Objects).</item>
/// </list>
/// Next: <c>geo.cities</c>, with <c>ParentField("CountryCode")</c> and parent lookup <c>geo.countries</c> (docs/design.md).
/// </summary>
public sealed class GeoLookups : ILookupModule
{
    public const string Countries = "countries";

    public void Register(ILookupBuilder lookups) =>
        lookups.For<Country>(Countries)
            .Label("Countries", "ISO 3166-1 countries and territories (alpha-2 codes), in Arabic and English.")
            .Source(_ => IsoCountries.All.AsQueryable())
            .Key(c => c.Code)
            .Text(c => c.NameAr)
            .Text("ar", c => c.NameAr)
            .Text("en", c => c.NameEn)
            .SearchOn(nameof(Country.NameAr), nameof(Country.NameEn), nameof(Country.Code), nameof(Country.Alpha3))
            .Columns(nameof(Country.Alpha3), nameof(Country.Numeric), nameof(Country.NameAr), nameof(Country.NameEn));
}
