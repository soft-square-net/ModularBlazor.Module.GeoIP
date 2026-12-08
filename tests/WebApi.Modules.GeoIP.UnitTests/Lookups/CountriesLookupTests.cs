using System.Globalization;
using soft.square.net.WebApi.Modules.GeoIP.UnitTests.Support;
using soft.square.net.WebApi.Modules.GeoIP.UseCases;
using soft.square.net.WebApi.Modules.GeoIP.Web;
using soft.square.net.WebApi.Modules.GeoIP.Web.Lookups;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.Lookups;

/// <summary><c>geo.countries</c>, run the way the host's lookup engine runs an in-memory source.</summary>
public sealed class CountriesLookupTests
{
    private static readonly LookupHarness Harness = new(new GeoLookups(), GeoIpPermissions.All.Select(p => p.Name));
    private static LookupHarness.Definition<Country> Countries => Harness.Get<Country>(GeoLookups.Countries);

    [Fact]
    public void The_key_is_geo_countries_and_needs_no_permission()
    {
        Harness.Names.Single().ShouldBe(GeoLookups.Countries);
        $"{new GeoIpModule().Manifest.RoutePrefix}.{GeoLookups.Countries}".ShouldBe("geo.countries");
        Countries.RequiredPermission.ShouldBeNull();
    }

    [Fact]
    public void It_lists_the_249_iso_countries_once_each()
    {
        IsoCountries.All.Count.ShouldBe(249);
        IsoCountries.All.Select(c => c.Code).Distinct().Count().ShouldBe(249);
        IsoCountries.All.ShouldAllBe(c => c.Code.Length == 2 && c.Alpha3.Length == 3 && c.Numeric.Length == 3
                                          && c.NameAr.Length > 0 && c.NameEn.Length > 0);

        var page = Countries.Search(null, take: 300, includeTotal: true);
        page.Total.ShouldBe(249);
        page.Items.Count.ShouldBe(249);
        page.HasMore.ShouldBeFalse();
    }

    [Fact]
    public void Pages_are_stable()
    {
        var first = Countries.Search(null, take: 100);
        var second = Countries.Search(null, skip: 100, take: 100);
        var third = Countries.Search(null, skip: 200, take: 100);

        first.HasMore.ShouldBeTrue();
        third.HasMore.ShouldBeFalse();
        first.Items.Concat(second.Items).Concat(third.Items).Select(i => i.Key).Distinct().Count().ShouldBe(249);
    }

    [Fact]
    public void The_text_is_arabic_by_default_and_english_for_english()
    {
        Countries.Resolve(["EG", "SA"], "ar").Select(i => i.Text).ShouldBe(new[] { "المملكة العربية السعودية", "مصر" }, ignoreOrder: true);
        Countries.Resolve(["EG"], "en").Single().Text.ShouldBe("Egypt");
        Countries.Resolve(["EG"], "fr").Single().Text.ShouldBe("مصر"); // any other language: the default (Arabic) text
    }

    [Fact]
    public void Unknown_keys_are_absent() =>
        Countries.Resolve(["ZZ", "XK", "EU", "eg"]).ShouldBeEmpty(); // keys are upper-case alpha-2, compared exactly

    [Theory]
    [InlineData("مصر", "EG")]
    [InlineData("السعودية", "SA")]
    [InlineData("egypt", "EG")]
    [InlineData("EGYPT", "EG")]
    [InlineData("deu", "DE")]   // alpha-3
    [InlineData("jordan", "JO")]
    public void Search_finds_either_name_or_code(string q, string code) =>
        Countries.Search(q, "ar").Items.Select(i => i.Key).ShouldContain(code);

    [Fact]
    public void Search_by_alpha2_code()
    {
        var page = Countries.Search("eg", "en", take: 100);

        page.Items.Select(i => i.Key).ShouldContain("EG"); // the code (and the name)
        page.Items.Select(i => i.Key).ShouldContain("ME"); // "Montenegro": a code search also matches names
    }

    [Fact]
    public void Search_with_no_match_is_empty() =>
        Countries.Search("zzzz").Items.ShouldBeEmpty();

    [Fact]
    public void The_arabic_list_is_in_arabic_order()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar");
        try
        {
            var texts = Countries.Search(null, "ar", take: 300).Items.Select(i => i.Text).ToList();
            texts.ShouldBe(texts.Order(StringComparer.Create(CultureInfo.GetCultureInfo("ar"), false)).ToArray());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void The_columns_are_the_codes_and_both_names() =>
        Countries.ColumnNames.ShouldBe(new[] { nameof(Country.Alpha3), nameof(Country.Numeric), nameof(Country.NameAr), nameof(Country.NameEn) });
}
