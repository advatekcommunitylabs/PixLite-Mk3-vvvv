using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using VL.Core.Import;

namespace Advatek;

[ProcessNode(HasStateOutput = false, Summary = "Scan once on the selected local IPv4 interface.")]
public sealed class Discover
{
    // ADAR 5.1.1, Mk3 family, any OEM, full MAC range, no exclusions.
    internal static readonly byte[] Query = Convert.FromHexString(
        "4469736350726F74 1201 0101 50697833 FFFFFFFF 000000000000 FFFFFFFFFFFF 0000".Replace(" ", ""));
    private Task<string[]>? scan;
    private bool previous;
    public string[] Addresses { get; private set; } = [];
    public string Results { get; private set; } = "";
    public bool Busy => scan != null;
    public string Error { get; private set; } = "";

    public void Update(string localAddress = "", bool trigger = false)
    {
        if (scan?.IsCompleted == true)
        {
            Addresses = scan.IsCompletedSuccessfully ? scan.Result : [];
            Results = scan.IsCompletedSuccessfully
                ? Addresses.Length == 0 ? "No controllers found" : string.Join(", ", Addresses)
                : "";
            Error = scan.Exception?.GetBaseException().Message ?? "";
            scan = null;
        }
        if (trigger && !previous && !Busy)
        {
            Addresses = [];
            Results = "";
            Error = "";
            scan = Scan(localAddress);
        }
        previous = trigger;
    }

    private static async Task<string[]> Scan(string localAddress)
    {
        var local = Controller.IPv4(localAddress);
        using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
        udp.JoinMulticastGroup(IPAddress.Parse("239.255.251.2"), local);
        udp.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, local.GetAddressBytes());
        await udp.SendAsync(Query, new IPEndPoint(IPAddress.Parse("239.255.251.1"), 49151)).ConfigureAwait(false);
        using var timeout = new CancellationTokenSource(500);
        var found = new SortedSet<string>(StringComparer.Ordinal);
        try
        {
            while (!timeout.IsCancellationRequested)
            {
                var reply = await udp.ReceiveAsync(timeout.Token).ConfigureAwait(false);
                if (Parse(reply.Buffer) is string ip) found.Add(ip);
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
        return [.. found];
    }

    internal static string? Parse(byte[] packet)
    {
        if (packet.Length is < 14 or > 8192 || !packet.AsSpan().StartsWith("DiscProt\x21\x02\x01\x01"u8))
            return null;
        try
        {
            using var doc = JsonDocument.Parse(packet.AsMemory(12));
            var root = doc.RootElement;
            if (root.GetProperty("prodFamily").GetInt32() != Controller.Family ||
                (root.TryGetProperty("inEmergRecovery", out var recovery) && recovery.GetBoolean())) return null;
            return Controller.IPv4(root.GetProperty("ipAddr").GetString() ?? "").ToString();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException
                                  or FormatException or ArgumentException) { return null; }
    }
}
