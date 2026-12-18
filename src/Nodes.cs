using VL.Core.Import;

[assembly: ImportAsIs]

namespace Advatek;

[ProcessNode(HasStateOutput = false, Summary = "Poll one PixLite Mk3. Wire Controller to PlayScene and Live.")]
public sealed class Status : IDisposable
{
    private readonly HttpClient? client;
    public Status() { }
    internal Status(HttpClient client) => this.client = client;

    private string? selected;
    private Task<Snapshot>? poll;
    private long next;
    public Controller? Controller { get; private set; }
    public bool Online => Controller?.Online == true;
    public string Mode { get; private set; } = "";
    public string Scene { get; private set; } = "";
    public string Health { get; private set; } = "";
    public string[] Fuses { get; private set; } = [];
    public string Error { get; private set; } = "";

    public string PowerMonitoring { get; private set; } = "Unknown";
    public int[] CurrentMilliamps { get; private set; } = [];

    public void Update(string address = "", bool enabled = false)
    {
        if (!enabled || selected != address)
        {
            Reset();
            if (!enabled) return;
            selected = address;
            try { Controller = new Controller(address, client); }
            catch (ArgumentException e) { Error = e.Message; return; }
        }

        if (Controller == null) return;
        if (poll?.IsCompleted == true)
        {
            var snapshot = poll.IsCompletedSuccessfully ? poll.Result : null;
            Controller.Online = snapshot != null;
            Display(snapshot, poll.Exception?.GetBaseException().Message ?? "Read timed out.");
            poll = null;
            next = Environment.TickCount64 + 1000;
        }
        if (poll == null && Environment.TickCount64 >= next) poll = Controller.Read();
    }

    private void Display(Snapshot? snapshot, string error)
    {
        Mode = snapshot?.Mode ?? "";
        Scene = snapshot?.Scene ?? "";
        Health = snapshot?.Health ?? "";
        Fuses = snapshot?.Fuses ?? [];
        Error = snapshot?.Error ?? error;
        PowerMonitoring = snapshot?.PowerMonitoring ?? "Unknown";
        CurrentMilliamps = snapshot?.CurrentMilliamps ?? [];
    }

    private void Reset()
    {
        Controller?.Close();
        selected = null;
        Controller = null;
        poll = null;
        next = 0;
        Display(null, "");
    }

    void IDisposable.Dispose() => Reset();
}

// One rising edge per action. Never queue or retry a playback command.
internal sealed class Command
{
    private Controller? target;
    private Task? pending;
    private bool previous;
    private string message = "";

    internal void Tick(Controller? controller, string? scene, bool trigger,
        out bool busy, out bool accepted, out string error)
    {
        accepted = false;
        if (target != controller)
        {
            target = controller;
            pending = null;
            message = "";
        }
        if (pending?.IsCompleted == true)
        {
            accepted = pending.IsCompletedSuccessfully;
            message = accepted ? "" : pending.Exception?.GetBaseException().Message ?? "Command timed out. Check Status.";
            pending = null;
        }
        if (trigger && !previous && pending == null)
        {
            message = controller == null ? "Connect Status first." : "";
            pending = controller?.Send(scene);
        }
        previous = trigger;
        busy = pending != null;
        error = message;
    }
}

[ProcessNode(HasStateOutput = false, Summary = "Loop a stored .scn file on a rising trigger.")]
public sealed class PlayScene
{
    private readonly Command command = new();
    public void Update(Controller? controller, string scene, bool trigger,
        out bool busy, out bool accepted, out string error) =>
        command.Tick(controller, scene ?? "", trigger, out busy, out accepted, out error);
}

[ProcessNode(HasStateOutput = false, Summary = "Return to live input on a rising trigger.")]
public sealed class Live
{
    private readonly Command command = new();
    public void Update(Controller? controller, bool trigger,
        out bool busy, out bool accepted, out string error) =>
        command.Tick(controller, null, trigger, out busy, out accepted, out error);
}
