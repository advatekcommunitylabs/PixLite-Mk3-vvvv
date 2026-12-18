using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Advatek;

internal sealed record Snapshot(string Mode, string Scene, string Health, string[] Fuses, string Error);

public sealed class Controller
{
    internal const int Family = 0x50697833;
    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseProxy = false, UseCookies = false
    }) { Timeout = TimeSpan.FromSeconds(2), MaxResponseContentBufferSize = 65536 };

    private readonly HttpClient http;
    private readonly string root;
    private readonly CancellationTokenSource stop = new();
    private int writing;
    internal bool Online;

    internal Controller(string address, HttpClient? client = null)
    {
        root = $"http://{IPv4(address)}/";
        http = client ?? Http;
    }

    internal static IPAddress IPv4(string address)
    {
        if (!IPAddress.TryParse(address, out var ip) || ip.GetAddressBytes().Length != 4 ||
            ip.ToString() != address || ip.GetAddressBytes()[0] is 0 or >= 224)
            throw new ArgumentException("Enter a unicast IPv4 address.");
        return ip;
    }

    internal void Close()
    {
        Online = false;
        stop.Cancel();
    }

    private async Task<JsonNode> Request(string? name = null, object? parameters = null)
    {
        // Keep the vendor's field order and send a fixed Content-Length.
        using var body = name == null ? null : new StringContent(
            JsonSerializer.Serialize(new { req = name, id = 1, @params = parameters }), Encoding.UTF8, "application/json");
        using var response = name is null
            ? await http.GetAsync(root + "ver", stop.Token).ConfigureAwait(false)
            : await http.PostAsync(root + "v1.9/?user=oper", body, stop.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(stop.Token).ConfigureAwait(false));
        if (json?["err"] is { } error)
            throw new InvalidDataException($"PixLite error {error["code"]}: {error["msg"]}");
        if ((string?)json?["resp"] != (name ?? "version") || (name != null && (int?)json?["id"] != 1))
            throw new InvalidDataException("Mismatched PixLite response.");
        return json?["result"] ?? throw new InvalidDataException("Missing PixLite result.");
    }

    private async Task Identify()
    {
        var v = await Request().ConfigureAwait(false);
        if ((int?)v["prodFamily"] != Family || v["apiVer"] is not JsonArray versions ||
            !versions.Any(x => (string?)x?["maj"] == "v1" && x["min"] is JsonArray { Count: 2 } m &&
                               (int?)m[0] <= 9 && (int?)m[1] >= 9))
            throw new InvalidDataException("Expected a PixLite Mk3 supporting API v1.9.");
        if ((bool?)v["operUser"]?["en"] != true || (bool?)v["operUser"]?["authReqd"] != false)
            throw new InvalidOperationException("This preview requires an enabled, password-free Operator.");
    }

    internal async Task<Snapshot> Read()
    {
        await Identify().ConfigureAwait(false);
        var result = await Request("statusRead", new { path = new[] { "" } }).ConfigureAwait(false);
        var s = result["status"] ?? throw new InvalidDataException("Missing status.");
        var state = s["state"];
        var mode = (string?)s["mode"] ?? throw new InvalidDataException("Missing mode.");
        var health = (string?)s["status"] ?? throw new InvalidDataException("Missing health.");
        var error = state?["err"]?.ToJsonString() ?? "";
        var file = state?["item"] != null ? state["file"] : s["params"]?["file"];
        var scene = mode == "playback" && error == "" && (string?)file is { } path &&
                    path.EndsWith(".scn", StringComparison.OrdinalIgnoreCase) ? path : "";
        string[] fuses = [];
        try
        {
            var stats = await Request("statisticRead", new { path = new[] { "pixPwrOuts.fuseGood" } }).ConfigureAwait(false);
            if (stats["statistic"]?["pixPwrOuts"]?["fuseGood"] is JsonArray values)
                fuses = values.Select(x => (bool?)x switch { true => "Good", false => "Fault", _ => "Unknown" }).ToArray();
        }
        catch (Exception e) when (!stop.IsCancellationRequested)
        {
            error = (error + " Fuse read: " + e.Message).Trim();
        }
        return new(mode, scene, health, fuses, error);
    }

    internal async Task Send(string? file)
    {
        if (!Online || stop.IsCancellationRequested) throw new InvalidOperationException("Controller offline.");
        if (file != null && (!file.EndsWith(".scn", StringComparison.Ordinal) || file.Length > 63 ||
            string.IsNullOrWhiteSpace(file[..^4]) || file.Any(c => c < 32 || c > 126 || "<>:\"/\\|?*".Contains(c))))
            throw new ArgumentException("Use the exact .scn filename without a path.");

        if (Interlocked.Exchange(ref writing, 1) != 0)
            throw new InvalidOperationException("Another command is in progress.");
        try
        {
            await Identify().ConfigureAwait(false);
            var result = file == null
                ? await Request("modeLive", new { fadeMs = 0 }).ConfigureAwait(false)
                : await Request("modePlayback", new { op = "File", file, cnt = 0, fadeMs = 0 }).ConfigureAwait(false);
            if (result["status"] is not JsonObject) throw new InvalidDataException("Missing acknowledgement.");
        }
        finally { Interlocked.Exchange(ref writing, 0); }
    }
}
