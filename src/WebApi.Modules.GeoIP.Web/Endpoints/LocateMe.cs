using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Modules.GeoIP.UseCases.Locate;

namespace soft.square.net.WebApi.Modules.GeoIP.Web.Endpoints;

/// <summary>
/// GET /ip/me: where the caller is (country, and city when the database has it). Anonymous and tenant-optional: it
/// only tells callers about themselves, and readers ask before they sign in (default language, edition banner).
/// <para>
/// The address is <c>HttpContext.Connection.RemoteIpAddress</c>, as the platform's forwarded-headers setup leaves it
/// (the gateway's <c>X-Forwarded-For</c>, honoured only from the proxies the platform trusts). This module never reads
/// a forwarding header itself, so a client can't claim another address.
/// </para>
/// </summary>
public sealed class LocateMe : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder app) =>
        app.MapGet("/ip/me", HandleAsync)
            .AllowAnonymous()
            .TenantOptional()
            .WithName("GeoIP_LocateMe")
            .WithSummary("Where the caller is: country (ISO 3166-1 alpha-2, the geo.countries key), and city when the database has it.");

    private static async Task<Results<Ok<GeoLocationDto>, ProblemHttpResult>> HandleAsync(HttpContext http, ISender sender, CancellationToken ct) =>
        (await sender.Send(new LocateCallerQuery(http.Connection.RemoteIpAddress), ct)).ToOkResult();
}
