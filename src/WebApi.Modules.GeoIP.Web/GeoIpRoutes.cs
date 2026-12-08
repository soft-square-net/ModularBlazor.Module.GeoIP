using Carter;
using soft.square.net.WebApi.Modules.GeoIP.Web.Endpoints;

namespace soft.square.net.WebApi.Modules.GeoIP.Web;

/// <summary>
/// The module's route table, and its only Carter module (the runtime maps the Carter modules of the entry assembly,
/// under <c>/api/geo</c>). Every endpoint is listed here once, in the order of the OpenAPI document. The lookups
/// (<c>/api/geo/lookups/...</c>) are mapped by the host from <see cref="Lookups.GeoLookups"/>.
/// </summary>
public sealed class GeoIpRoutes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var geo = app.MapGroup("").WithTags("GeoIP");

        LocateMe.Map(geo);
        LocateAddress.Map(geo);
    }
}
