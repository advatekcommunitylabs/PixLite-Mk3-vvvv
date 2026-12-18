using Advatek;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;

static void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
}

var packet = Encoding.UTF8.GetBytes("DiscProt\x21\x02\x01\x01" +
    """{"prodFamily":1349089331,"ipAddr":"192.0.2.4","inEmergRecovery":false}""");
Check(Discover.Parse(packet) == "192.0.2.4", "Discovery reply");
Check(Discover.Parse(packet[..15]) == null, "Truncated JSON");
packet[8] = 0;
Check(Discover.Parse(packet) == null, "Wrong opcode");
Check(Convert.ToHexString(Discover.Query) ==
    "4469736350726F741201010150697833FFFFFFFF000000000000FFFFFFFFFFFF0000", "Discovery request");
var discover = new Discover();
discover.Update("", true);
discover.Update("", true);
Check(!discover.Busy && discover.Error != "", "Invalid adapter and held trigger");

var fake = new Device();
using var http = new HttpClient(fake);
using var status = new Status(http);
const string address = "192.0.2.4";
status.Update(address, false);
Check(status.Controller == null && fake.Requests.Count == 0, "Silent default");
async Task Poll()
{
    status.Update(address, true);
    await Task.Delay(20);
    status.Update(address, true);
}
await Poll();
Check(status.Online && status.Mode == "live" && status.Scene == "" && status.Health == "Normal", status.Error);
Check(status.Fuses.SequenceEqual(["Good", "Fault", "Unknown"]), "Per-port states");
Check(status.PowerMonitoring == "Available" && status.CurrentMilliamps.SequenceEqual([0,180,250]), "Zero load is a reading");
Check(fake.Requests.Last().Contains("pixPwrOuts"), "Whole power object");
var play = new PlayScene();
play.Update(status.Controller, "Idle.scn", true, out var busy, out _, out _);
Check(busy, "Command started");
await Task.Delay(20);
play.Update(status.Controller, "Idle.scn", true, out busy, out var accepted, out var error);
Check(!busy && accepted && error == "", "Scene acknowledged");
for (int i = 0; i < 50; i++) play.Update(status.Controller, "Idle.scn", true, out _, out _, out _);
Check(fake.Requests.Count(x => x.Contains("modePlayback")) == 1, "Held trigger");
Check(fake.Requests.Last() == """{"req":"modePlayback","id":1,"params":{"op":"File","file":"Idle.scn","cnt":0,"fadeMs":0}}""", "Playback wire format");
Check(status.Mode == "live", "Acknowledgement did not overwrite Status");
await Task.Delay(1050);
await Poll();
Check(status.Scene == "Idle.scn" && status.Mode == "playback", "Readback");
play.Update(status.Controller, "", false, out _, out _, out _);
play.Update(status.Controller, "../Idle.scn", true, out _, out _, out _);
play.Update(status.Controller, "", false, out _, out accepted, out error);
Check(!accepted && error != "" && fake.Requests.Count(x => x.Contains("modePlayback")) == 1, "Invalid filename");
var live = new Live();
live.Update(status.Controller, true, out _, out _, out _);
await Task.Delay(20);
live.Update(status.Controller, false, out _, out accepted, out error);
Check(accepted && fake.Requests.Last() == """{"req":"modeLive","id":1,"params":{"fadeMs":0}}""", "Live");
fake.Reject = true;
live.Update(status.Controller, true, out _, out _, out _);
await Task.Delay(20);
live.Update(status.Controller, false, out _, out accepted, out error);
Check(!accepted && error.Contains("Denied"), "Rejected command");
fake.Reject = false;
var count = fake.Requests.Count;
fake.Protected = true;
live.Update(status.Controller, true, out _, out _, out _);
await Task.Delay(20);
live.Update(status.Controller, false, out _, out accepted, out error);
Check(!accepted && error.Contains("Operator") && fake.Requests.Count == count, "No writes to protected operator");
fake.Protected = false;
fake.Family = 0;
live.Update(status.Controller, true, out _, out _, out _);
await Task.Delay(20);
live.Update(status.Controller, false, out _, out accepted, out error);
Check(!accepted && error.Contains("Mk3") && fake.Requests.Count == count, "Wrong controller family");
fake.Family = 1349089331;
fake.Missing = true;
play.Update(status.Controller, "Missing.scn", true, out _, out _, out _);
await Task.Delay(20);
play.Update(status.Controller, "Missing.scn", false, out _, out accepted, out error);
Check(!accepted && error.Contains("16") && !fake.Playing, "Missing file must not start playback");
fake.Missing = false;
fake.Offline = true;
await Task.Delay(1050);
await Poll();
Check(!status.Online && status.Mode == "" && status.Scene == "" && status.Fuses.Length == 0 && status.Error != "", "Stale outputs");
fake.Offline = false;
fake.Powered = false;
await Task.Delay(1050);
await Poll();
Check(status.Online && status.Mode == "live" && status.Error == "" && status.Fuses.Length == 0, "Reconnect without powered outputs");
Check(fake.Requests.Count(x => x.Contains("modePlayback")) == 2, "No replay after recovery");
Check(status.PowerMonitoring == "Unsupported" && status.CurrentMilliamps.Length == 0, "Explicit null power");
var old = status.Controller;
status.Update("not-an-address", true);
Check(status.Controller == null && !status.Online && status.Error != "", "Invalid address must clear status");
live.Update(old, true, out _, out _, out _);
live.Update(old, false, out _, out accepted, out error);
Check(!accepted && error.Contains("offline"), "Old connection disabled");
status.Update(address, false);
Check(status.Controller == null && status.Error == "", "Disable");
async Task Switch(string ip, string expected, int fuseCount, int currentCount, bool error = false)
{
    status.Update(ip, true);
    Check(!status.Online && status.Fuses.Length == 0 && status.CurrentMilliamps.Length == 0 &&
          status.PowerMonitoring == "Unknown", "Clear on switch");
    for (int i = 0; i < 100 && !status.Online; i++)
    {
        await Task.Delay(10);
        status.Update(ip, true);
    }
    Check(status.Online && status.PowerMonitoring == expected && status.Fuses.Length == fuseCount &&
          status.CurrentMilliamps.Length == currentCount && (status.Error != "") == error, ip);
}
fake.Powered = true;
await Switch(address, "Available", 3, 3);
play.Update(status.Controller, "Idle.scn", true, out _, out _, out _);
await Task.Delay(30);
var plays = fake.Requests.Count(x => x.Contains("modePlayback"));
fake.Powered = false;
await Switch("192.0.2.16", "Unsupported", 0, 0);
play.Update(status.Controller, "Idle.scn", true, out _, out _, out _);
Check(fake.Requests.Count(x => x.Contains("modePlayback")) == plays, "Held trigger across controllers");
fake.Powered = true;
await Switch(address, "Available", 3, 3);
fake.Statistics = new { };
await Switch("192.0.2.5", "Unknown", 0, 0, true);
fake.Statistics = new { pixPwrOuts = new { current = new object[] { 0, "invalid" }, fuseGood = new[] { true, false } } };
await Switch("192.0.2.6", "Available", 2, 0, true);
fake.Statistics = new { pixPwrOuts = new { current = new[] { 10 }, fuseGood = "invalid" } };
await Switch("192.0.2.7", "Available", 0, 1, true);
status.Update("", false);
Check(status.PowerMonitoring == "Unknown" && status.CurrentMilliamps.Length == 0, "Clear on disable");
Console.WriteLine("PASS: Discover, Status, PlayScene, Live. No devices contacted.");

sealed class Device : HttpMessageHandler
{
    public List<string> Requests = [];
    public bool Offline, Reject, Protected;
    public int Family = 1349089331;
    public bool Missing;
    public object? Statistics;
    public bool Powered = true;
    public bool Playing => playback;
    private bool playback;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (Offline) throw new HttpRequestException("Disconnected");
        if (request.RequestUri!.PathAndQuery == "/ver")
            return new() { Content = JsonContent.Create(new { resp = "version", result = new { prodFamily = Family,
                apiVer = new[] { new { maj = "v1", min = new[] { 0, 10 } } },
                operUser = new { en = true, authReqd = Protected } } }) };
        if (request.RequestUri.PathAndQuery != "/v1.9/?user=oper") throw new Exception("Wrong API");
        var body = await request.Content!.ReadAsStringAsync(token);
        Requests.Add(body);
        using var doc = JsonDocument.Parse(body);
        var resp = doc.RootElement.GetProperty("req").GetString();
        if (Reject) return new() { Content = JsonContent.Create(new { err = new { code = 4, msg = "Denied" } }) };
        if (Missing && resp == "modePlayback")
            return new() { Content = JsonContent.Create(new { resp, id = 1, err = new { code = 16, msg = "File not found" } }) };
        if (resp == "modePlayback") playback = true;
        if (resp == "modeLive") playback = false;
        object result = resp switch
        {
            "statisticRead" => new { statistic = Statistics ?? new { pixPwrOuts = Powered ? new { fuseGood = new bool?[] { true, false, null }, current = new[] { 0, 180, 250 } } : null } },
            "statusRead" or "modeLive" or "modePlayback" => new { status = new { mode = playback ? "playback" : "live",
                status = "Normal", @params = new { file = "Idle.scn" } } },
            _ => throw new Exception("Unexpected operation")
        };
        return new() { Content = JsonContent.Create(new { resp, id = 1, result }) };
    }
}
