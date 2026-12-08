namespace soft.square.net.WebApi.Modules.GeoIP.UseCases;

/// <summary>Module settings (section <c>GeoIP</c>; defaults in the manifest, changed on the Host Modules page).</summary>
public sealed class GeoIpOptions
{
    /// <summary>
    /// The MaxMind-format database file (<c>.mmdb</c>): DB-IP Lite country or city, MaxMind GeoLite2 or GeoIP2. An
    /// absolute path on the WebApi's disk (or a mounted volume). Empty, missing or unreadable: every address is unknown
    /// (the module still runs). The file is opened when the module loads; to switch to a new file, change the setting
    /// (the module reloads with it).
    /// </summary>
    public string? DatabasePath { get; set; }
}
