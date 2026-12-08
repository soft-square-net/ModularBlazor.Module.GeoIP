namespace soft.square.net.WebApi.Modules.GeoIP.UseCases;

/// <summary>The module's permissions. Admins grant them per tenant.</summary>
public static class GeoIpPermissions
{
    public static IReadOnlyList<PermissionDefinition> All { get; } = [];
}
