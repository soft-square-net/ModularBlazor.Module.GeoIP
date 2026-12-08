using System.Net;
using System.Net.Sockets;

namespace soft.square.net.WebApi.Modules.GeoIP.Core.Locations;

/// <summary>Which addresses a geo database can place: public unicast ones only.</summary>
public static class IpAddresses
{
    /// <summary>An IPv4-mapped IPv6 address (<c>::ffff:1.2.3.4</c>, what a dual-stack socket reports) as IPv4.</summary>
    public static IPAddress Normalize(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    /// <summary>
    /// False for loopback, unspecified, private (10/8, 172.16/12, 192.168/16, fc00::/7), carrier-grade NAT (100.64/10),
    /// link-local (169.254/16, fe80::/10), documentation, multicast and other reserved ranges.
    /// </summary>
    public static bool IsPublic(IPAddress address)
    {
        address = Normalize(address);
        if (IPAddress.IsLoopback(address)) return false;
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] switch
            {
                0 or 10 or 127 => false,
                100 when b[1] is >= 64 and <= 127 => false,
                169 when b[1] == 254 => false,
                172 when b[1] is >= 16 and <= 31 => false,
                192 when b[1] == 168 => false,
                192 when b[1] == 0 && b[2] is 0 or 2 => false,        // 192.0.0/24 protocol assignments, 192.0.2/24 TEST-NET-1
                198 when b[1] is 18 or 19 => false,                   // benchmarking
                198 when b[1] == 51 && b[2] == 100 => false,           // TEST-NET-2
                203 when b[1] == 0 && b[2] == 113 => false,            // TEST-NET-3
                >= 224 => false,                                       // multicast, reserved, broadcast
                _ => true
            };
        }
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.Equals(IPAddress.IPv6None) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast) return false;
            var b = address.GetAddressBytes();
            if ((b[0] & 0xFE) == 0xFC) return false;                  // fc00::/7 unique local
            if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8) return false; // 2001:db8::/32 documentation
            return true;
        }
        return false;
    }
}
