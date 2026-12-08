namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.Support;

/// <summary>Small databases in the GeoIP2 / DB-IP record layout. The addresses are documentation-style picks, not real assignments.</summary>
public static class TestDatabases
{
    private static Dictionary<string, object> Place(string code, string en) =>
        new() { ["iso_code"] = code, ["names"] = new Dictionary<string, object> { ["en"] = en } };

    /// <summary>A country database (like DB-IP Country Lite): 41.32.0.0/16 Egypt, 2.88.0.0/16 Saudi Arabia, 81.2.69.0/24 "ZZ".</summary>
    public static MmdbWriter Country() =>
        new MmdbWriter("DBIP-Country-Lite")
            .Add("41.32.0.0/16", new Dictionary<string, object>
            {
                ["continent"] = new Dictionary<string, object> { ["code"] = "AF" },
                ["country"] = Place("EG", "Egypt")
            })
            .Add("2.88.0.0/16", new Dictionary<string, object>
            {
                ["continent"] = new Dictionary<string, object> { ["code"] = "AS" },
                ["country"] = Place("SA", "Saudi Arabia")
            })
            .Add("81.2.69.0/24", new Dictionary<string, object> { ["country"] = Place("ZZ", "Unknown") });

    /// <summary>A city database (like DB-IP City Lite / GeoLite2-City): 41.33.0.0/16 Cairo, and 5.1.0.0/16 with only a registered country (AE).</summary>
    public static MmdbWriter City() =>
        new MmdbWriter("GeoLite2-City")
            .Add("41.33.0.0/16", new Dictionary<string, object>
            {
                ["city"] = new Dictionary<string, object> { ["names"] = new Dictionary<string, object> { ["en"] = "Cairo" } },
                ["continent"] = new Dictionary<string, object> { ["code"] = "AF" },
                ["country"] = Place("EG", "Egypt"),
                ["subdivisions"] = new List<object> { Place("C", "Cairo Governorate") }
            })
            .Add("5.1.0.0/16", new Dictionary<string, object> { ["registered_country"] = Place("AE", "United Arab Emirates") });
}
