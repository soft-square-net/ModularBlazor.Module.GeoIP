using Microsoft.Extensions.Logging.Abstractions;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure.Resolvers;
using soft.square.net.WebApi.Modules.GeoIP.UnitTests.Support;
using soft.square.net.WebApi.Modules.GeoIP.UseCases;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.Resolvers;

/// <summary>The MMDB resolver over databases the tests write (<see cref="MmdbWriter"/>), opened from a file like a configured one.</summary>
public sealed class MmdbResolverTests : IDisposable
{
    private readonly List<string> _files = [];

    private IGeoIpResolver Open(MmdbWriter database)
    {
        var path = database.WriteTempFile();
        _files.Add(path);
        var resolver = InfrastructureServiceExtensions.CreateResolver(new GeoIpOptions { DatabasePath = path }, NullLoggerFactory.Instance);
        resolver.ShouldBeOfType<MmdbGeoIpResolver>();
        return resolver;
    }

    public void Dispose()
    {
        foreach (var file in _files)
            try { File.Delete(file); } catch (IOException) { } // still mapped on some platforms: the temp folder keeps it
    }

    [Fact]
    public void A_country_database_gives_the_country()
    {
        using var resolver = (MmdbGeoIpResolver)Open(TestDatabases.Country());

        var egypt = resolver.Resolve(IPAddress.Parse("41.32.10.20"));
        egypt.CountryCode.ShouldBe("EG");
        egypt.Precision.ShouldBe(GeoPrecision.Country);
        egypt.ContinentCode.ShouldBe("AF");
        egypt.City.ShouldBeNull();
        egypt.Source.ShouldBe("DBIP-Country-Lite");

        resolver.Resolve(IPAddress.Parse("2.88.1.1")).CountryCode.ShouldBe("SA");
    }

    [Fact]
    public void The_database_is_described()
    {
        using var resolver = (MmdbGeoIpResolver)Open(TestDatabases.Country());

        resolver.Database.Loaded.ShouldBeTrue();
        resolver.Database.Type.ShouldBe("DBIP-Country-Lite");
        resolver.Database.BuildDate.ShouldBe(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void An_ipv4_mapped_ipv6_address_is_looked_up_as_ipv4()
    {
        using var resolver = (MmdbGeoIpResolver)Open(TestDatabases.Country());

        resolver.Resolve(IPAddress.Parse("::ffff:41.32.10.20")).CountryCode.ShouldBe("EG");
    }

    [Theory]
    [InlineData("8.8.8.8")]              // not in the database
    [InlineData("81.2.69.1")]            // ZZ: not an ISO 3166-1 country
    [InlineData("2001:4860:4860::8888")] // IPv6 in an IPv4-only database
    [InlineData("127.0.0.1")]
    [InlineData("10.1.2.3")]
    [InlineData("192.168.1.1")]
    [InlineData("100.64.0.1")]
    [InlineData("::1")]
    [InlineData("fd00::1")]
    public void What_the_database_cannot_place_is_unknown(string address)
    {
        using var resolver = (MmdbGeoIpResolver)Open(TestDatabases.Country());

        resolver.Resolve(IPAddress.Parse(address)).ShouldBe(GeoLocation.Unknown);
    }

    [Fact]
    public void A_city_database_gives_the_city_and_subdivision()
    {
        using var resolver = (MmdbGeoIpResolver)Open(TestDatabases.City());

        var cairo = resolver.Resolve(IPAddress.Parse("41.33.200.1"));
        cairo.CountryCode.ShouldBe("EG");
        cairo.Precision.ShouldBe(GeoPrecision.City);
        cairo.City.ShouldBe("Cairo");
        cairo.SubdivisionCode.ShouldBe("C");
    }

    [Fact]
    public void Without_a_country_the_registered_country_is_used()
    {
        using var resolver = (MmdbGeoIpResolver)Open(TestDatabases.City());

        var location = resolver.Resolve(IPAddress.Parse("5.1.2.3"));
        location.CountryCode.ShouldBe("AE");
        location.Precision.ShouldBe(GeoPrecision.Country);
    }
}
