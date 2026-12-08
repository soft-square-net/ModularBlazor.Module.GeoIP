using soft.square.net.WebApi.Modules.GeoIP.UseCases.Locate;

namespace soft.square.net.WebApi.Modules.GeoIP.Web.Endpoints;

/// <summary>GET /ip?address=: where any address is. Needs <c>geoip.locate</c>: it tells where someone else is.</summary>
public sealed class LocateAddress : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder app) =>
        app.MapGet("/ip", HandleAsync)
            .RequirePermission(GeoIpPermissions.Locate)
            .WithName("GeoIP_LocateAddress")
            .WithSummary("Where an IPv4 or IPv6 address is: country, and city when the database has it. 400 for text that is not an address.");

    private static async Task<Results<Ok<GeoLocationDto>, ProblemHttpResult>> HandleAsync(string? address, ISender sender, CancellationToken ct) =>
        (await sender.Send(new LocateAddressQuery(address), ct)).ToOkResult();
}
