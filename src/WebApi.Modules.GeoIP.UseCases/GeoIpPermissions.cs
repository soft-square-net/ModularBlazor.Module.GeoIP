namespace soft.square.net.WebApi.Modules.GeoIP.UseCases;

/// <summary>
/// The module's permissions. Admins grant them per tenant. Locating the caller's own address and the
/// <c>geo.countries</c> lookup need none (public, non-personal data).
/// </summary>
public static class GeoIpPermissions
{
    /// <summary>Locate any address (support, abuse handling): it tells where someone else is.</summary>
    public const string Locate = "geoip.locate";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Locate, "Locate any IP address (country and city).")
    ];
}
