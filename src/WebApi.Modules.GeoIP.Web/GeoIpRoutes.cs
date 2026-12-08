using Carter;

namespace soft.square.net.WebApi.Modules.GeoIP.Web;

/// <summary>
/// The module's route table, and its only Carter module (the runtime maps the Carter modules of the entry assembly,
/// under <c>/api/geo</c>). Every endpoint is listed here once, in the order of the OpenAPI document.
/// </summary>
public sealed class GeoIpRoutes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        _ = app.MapGroup("").WithTags("GeoIP");
    }
}
