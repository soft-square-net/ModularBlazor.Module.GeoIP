using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace soft.square.net.WebApi.Modules.GeoIP.UnitTests.Support;

/// <summary>
/// Writes a small IPv4 MaxMind DB file (format 2.0, 24-bit records) for the tests, so the resolver reads a real
/// <c>.mmdb</c> without a downloaded database: a binary search tree over the networks, the data section, then the
/// metadata. Values: string, uint (uint32), ushort (uint16), ulong (uint64), bool, map
/// (<c>Dictionary&lt;string, object&gt;</c>) and array (<c>List&lt;object&gt;</c>).
/// Spec: https://maxmind.github.io/MaxMind-DB/
/// </summary>
public sealed class MmdbWriter(string databaseType)
{
    private readonly List<(byte[] Network, int Prefix, object Data)> _networks = [];

    public MmdbWriter Add(string cidr, object data)
    {
        var slash = cidr.IndexOf('/');
        var address = IPAddress.Parse(cidr[..slash]);
        if (address.AddressFamily != AddressFamily.InterNetwork) throw new ArgumentException("IPv4 networks only.");
        _networks.Add((address.GetAddressBytes(), int.Parse(cidr[(slash + 1)..]), data));
        return this;
    }

    public byte[] Build()
    {
        // The tree: one node per prefix bit along each network; a leaf record points into the data section.
        var root = new Node();
        var data = new List<byte>();
        foreach (var (network, prefix, value) in _networks)
        {
            var offset = data.Count;
            Encode(data, value);
            var node = root;
            for (var bit = 0; bit < prefix; bit++)
            {
                var side = (network[bit / 8] >> (7 - bit % 8)) & 1;
                if (bit == prefix - 1)
                {
                    node.Children[side] = new Leaf(offset);
                    break;
                }
                node = node.Children[side] as Node ?? (Node)(node.Children[side] = new Node());
            }
        }

        var nodes = new List<Node>();
        Number(root, nodes);
        var nodeCount = nodes.Count;

        var file = new List<byte>();
        foreach (var node in nodes)
            foreach (var child in node.Children)
            {
                var record = child switch
                {
                    Node n => n.Id,
                    Leaf leaf => nodeCount + 16 + leaf.Offset,
                    _ => nodeCount // no data
                };
                file.Add((byte)(record >> 16));
                file.Add((byte)(record >> 8));
                file.Add((byte)record);
            }
        file.AddRange(new byte[16]); // the data section separator
        file.AddRange(data);

        file.AddRange([0xAB, 0xCD, 0xEF]);
        file.AddRange(Encoding.ASCII.GetBytes("MaxMind.com"));
        Encode(file, new Dictionary<string, object>
        {
            ["binary_format_major_version"] = (ushort)2,
            ["binary_format_minor_version"] = (ushort)0,
            ["build_epoch"] = (ulong)new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(),
            ["database_type"] = databaseType,
            ["description"] = new Dictionary<string, object> { ["en"] = "ModularBlazor GeoIP test database" },
            ["ip_version"] = (ushort)4,
            ["languages"] = new List<object> { "en" },
            ["node_count"] = (uint)nodeCount,
            ["record_size"] = (ushort)24
        });
        return [.. file];
    }

    /// <summary>Writes the database to a new temporary file and returns its path.</summary>
    public string WriteTempFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"geoip-test-{Guid.NewGuid():N}.mmdb");
        File.WriteAllBytes(path, Build());
        return path;
    }

    private static void Number(Node node, List<Node> nodes)
    {
        node.Id = nodes.Count;
        nodes.Add(node);
        foreach (var child in node.Children)
            if (child is Node n) Number(n, nodes);
    }

    private static void Encode(List<byte> output, object value)
    {
        switch (value)
        {
            case string text:
                var bytes = Encoding.UTF8.GetBytes(text);
                Control(output, 2, bytes.Length);
                output.AddRange(bytes);
                break;
            case IDictionary<string, object> map:
                Control(output, 7, map.Count);
                foreach (var (key, item) in map)
                {
                    Encode(output, key);
                    Encode(output, item);
                }
                break;
            case IList<object> array:
                Control(output, 11, array.Count);
                foreach (var item in array) Encode(output, item);
                break;
            case ushort u16:
                Unsigned(output, 5, u16);
                break;
            case uint u32:
                Unsigned(output, 6, u32);
                break;
            case ulong u64:
                Unsigned(output, 9, u64);
                break;
            case bool flag:
                Control(output, 14, flag ? 1 : 0);
                break;
            default:
                throw new ArgumentException($"Cannot encode {value.GetType().Name}.");
        }
    }

    /// <summary>A big-endian unsigned integer in as few bytes as it needs (0 takes none).</summary>
    private static void Unsigned(List<byte> output, int type, ulong value)
    {
        Span<byte> buffer = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(buffer, value);
        var start = 0;
        while (start < 8 && buffer[start] == 0) start++;
        Control(output, type, 8 - start);
        output.AddRange(buffer[start..].ToArray());
    }

    /// <summary>The control byte (type in the top 3 bits, size in the low 5), the extended type byte, then the size bytes.</summary>
    private static void Control(List<byte> output, int type, int size)
    {
        var first = type <= 7 ? type << 5 : 0;
        byte[] sizeBytes;
        if (size < 29) { first |= size; sizeBytes = []; }
        else if (size < 285) { first |= 29; sizeBytes = [(byte)(size - 29)]; }
        else if (size < 65821) { first |= 30; var s = size - 285; sizeBytes = [(byte)(s >> 8), (byte)s]; }
        else { first |= 31; var s = size - 65821; sizeBytes = [(byte)(s >> 16), (byte)(s >> 8), (byte)s]; }

        output.Add((byte)first);
        if (type > 7) output.Add((byte)(type - 7));
        output.AddRange(sizeBytes);
    }

    private sealed class Node
    {
        public int Id { get; set; }
        public object?[] Children { get; } = new object?[2];
    }

    private sealed record Leaf(int Offset);
}
