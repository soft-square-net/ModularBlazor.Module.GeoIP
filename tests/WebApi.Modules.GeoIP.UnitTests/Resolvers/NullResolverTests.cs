using Microsoft.Extensions.Logging.Abstractions;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure;
using soft.square.net.WebApi.Modules.GeoIP.Infrastructure.Resolvers;
using soft.square.net.WebApi.Modules.GeoIP.UseCases;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.Resolvers;

public sealed class NullResolverTests
{
    [Theory]
    [InlineData("8.8.8.8")]
    [InlineData("2001:4860:4860::8888")]
    public void Every_address_is_unknown(string address)
    {
        var location = NullGeoIpResolver.Instance.Resolve(IPAddress.Parse(address));

        location.ShouldBe(GeoLocation.Unknown);
        location.IsKnown.ShouldBeFalse();
        NullGeoIpResolver.Instance.Database.Loaded.ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void No_database_path_gives_the_null_resolver(string? path) =>
        InfrastructureServiceExtensions.CreateResolver(new GeoIpOptions { DatabasePath = path }, NullLoggerFactory.Instance)
            .ShouldBeSameAs(NullGeoIpResolver.Instance);

    [Fact]
    public void A_missing_file_gives_the_null_resolver() =>
        InfrastructureServiceExtensions.CreateResolver(
                new GeoIpOptions { DatabasePath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.mmdb") },
                NullLoggerFactory.Instance)
            .ShouldBeSameAs(NullGeoIpResolver.Instance);

    [Fact]
    public void A_file_that_is_not_a_database_gives_the_null_resolver()
    {
        var path = Path.Combine(Path.GetTempPath(), $"not-a-db-{Guid.NewGuid():N}.mmdb");
        File.WriteAllText(path, "not a MaxMind database");
        try
        {
            InfrastructureServiceExtensions.CreateResolver(new GeoIpOptions { DatabasePath = path }, NullLoggerFactory.Instance)
                .ShouldBeSameAs(NullGeoIpResolver.Instance);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
