using soft.square.net.WebApi.Modules.GeoIP.Web;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests;

public sealed class ManifestTests
{
    [Fact]
    public void The_module_is_geoip_under_the_geo_prefix()
    {
        var manifest = new GeoIpModule().Manifest;

        manifest.Id.ShouldBe("geoip");
        manifest.RoutePrefix.ShouldBe("geo");
        manifest.Permissions.ShouldAllBe(p => p.Name.StartsWith("geoip."));
    }
}
