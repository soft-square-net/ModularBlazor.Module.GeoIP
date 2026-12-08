using System.Globalization;
using Ardalis.Result;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure.Resolvers;
using soft.square.net.WebApi.Modules.GeoIP.UseCases.Locate;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.UseCases;

public sealed class LocateTests
{
    private static IGeoIpResolver Egypt()
    {
        var resolver = Substitute.For<IGeoIpResolver>();
        resolver.Resolve(Arg.Any<IPAddress>()).Returns(new GeoLocation("EG", GeoPrecision.City) { City = "Cairo", Source = "DBIP-City-Lite" });
        return resolver;
    }

    private static async Task<Result<GeoLocationDto>> InCulture(string culture, Func<ValueTask<Result<GeoLocationDto>>> call)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try { return await call(); }
        finally { CultureInfo.CurrentUICulture = previous; }
    }

    [Fact]
    public async Task An_address_is_described_in_arabic_by_default()
    {
        var result = await InCulture("ar", () => new LocateAddressHandler(Egypt()).Handle(new LocateAddressQuery("41.33.1.1"), default));

        result.IsSuccess.ShouldBeTrue();
        result.Value.CountryCode.ShouldBe("EG");
        result.Value.CountryName.ShouldBe("مصر");
        result.Value.CountryNameEn.ShouldBe("Egypt");
        result.Value.City.ShouldBe("Cairo");
        result.Value.Precision.ShouldBe("City");
    }

    [Fact]
    public async Task An_english_request_gets_the_english_name()
    {
        var result = await InCulture("en-US", () => new LocateAddressHandler(Egypt()).Handle(new LocateAddressQuery(" 41.33.1.1 "), default));

        result.Value.CountryName.ShouldBe("Egypt");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not an ip")]
    [InlineData("300.1.1.1")]
    public async Task Text_that_is_not_an_address_is_invalid(string? address)
    {
        var result = await new LocateAddressHandler(Egypt()).Handle(new LocateAddressQuery(address), default);

        result.Status.ShouldBe(ResultStatus.Invalid);
    }

    [Fact]
    public async Task A_caller_without_an_address_is_unknown()
    {
        var result = await new LocateCallerHandler(Egypt()).Handle(new LocateCallerQuery(null), default);

        result.IsSuccess.ShouldBeTrue();
        result.Value.CountryCode.ShouldBeNull();
        result.Value.Precision.ShouldBe("None");
    }

    [Fact]
    public async Task Without_a_database_the_caller_is_unknown()
    {
        var result = await new LocateCallerHandler(NullGeoIpResolver.Instance).Handle(new LocateCallerQuery(IPAddress.Parse("8.8.8.8")), default);

        result.Value.CountryCode.ShouldBeNull();
        result.Value.Source.ShouldBeNull();
    }
}
