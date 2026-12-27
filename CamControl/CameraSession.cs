using System.Diagnostics;
using System.Windows.Threading;

namespace CamControl;

internal sealed class CameraSession : IDisposable
{
    public static readonly int[] Buttons = [1, 2, 3, 4, 5, 6, 9];
    private readonly string? profileDirectory;
    private readonly Dictionary<int, string> names, demoNames = PresetSettings.Defaults();
    private readonly HashSet<int> storedNameButtons;
    private readonly Dictionary<int, int> numbers, demoNumbers = PresetSettings.DefaultNumbers();
    private AutomaticPositions automatic, demoAutomatic = new();
    private HttpClient? demoClient;
    private DispatcherTimer? demoTimer;
    private readonly Stopwatch demoClock = new();
    private CameraTarget cameraTarget = new(CameraSettings.DefaultCameraIp);
    public DemoCamera Demo { get; } = new();
    public bool IsDemo { get; private set; }
    public bool IsCamDummy => profileDirectory != null;
    public CamControlService Service { get; private set; }
    public CameraController Controller { get; private set; }
    public CameraTarget Target => IsDemo ? cameraTarget : Service.Target;
    public IReadOnlyDictionary<int, string> Names => IsDemo ? demoNames : names;
    public IReadOnlyDictionary<int, int> Numbers => IsDemo ? demoNumbers : numbers;
    public AutomaticPositions Automatic => IsDemo ? demoAutomatic : automatic;
    public CameraSession(bool demo) : this(new CamControlService(), profileDirectory: null)
    {
        if (demo) SwitchMode(true);
    }

    private static string CamDummyProfileDirectory => Path.Combine(Path.GetDirectoryName(CameraSettings.FilePath)!, "CamDummy");

    public static CameraSession ForCamDummy() => new(CamControlService.ForCamDummy(), CamDummyProfileDirectory);

    public static string CamDummyProfilePath(string normalPath) => Path.Combine(CamDummyProfileDirectory, Path.GetFileName(normalPath));

    public string ProfilePath(string normalPath) => profileDirectory is null
        ? normalPath : Path.Combine(profileDirectory, Path.GetFileName(normalPath));

    private CameraSession(CamControlService service, string? profileDirectory)
    {
        this.profileDirectory = profileDirectory;
        names = PresetSettings.Load(ProfilePath(PresetSettings.FilePath), out storedNameButtons);
        numbers = PresetSettings.LoadNumbers(ProfilePath(PresetSettings.FilePath));
        automatic = AutomaticPositions.Load(ProfilePath(AutomaticPositions.FilePath));
        Service = service; Controller = new(Service);
    }
    // An injected transport allows full-window command/lifecycle checks without
    // contacting hardware or inheriting the user's automatic startup choices.
    internal CameraSession(CamControlService service, AutomaticPositions? automatic = null) : this(service, profileDirectory: null)
    {
        this.automatic = automatic ?? new();
    }
    // Caller has suspended input and awaited all stops on the previous service.
    public void SwitchMode(bool demo)
    {
        if (IsCamDummy || demo == IsDemo) return;
        StopDemoSimulation();
        cameraTarget = Target;
        Controller.Dispose(); Service.Dispose(); demoClient?.Dispose(); demoClient = null;
        if (demo)
        {
            Demo.Apply($"?ptzcmd&poscall&{(demoAutomatic.StartPreset is { } start ? demoNumbers[start] : 4)}");
            demoClient = new(new DemoCameraHandler(Demo));
            Service = new(demoClient, cameraTarget.Ip);
            // One simulation clock per session, independent of preview visibility
            // and of how many previews (main window/editor) are loaded.
            demoTimer = new() { Interval = TimeSpan.FromMilliseconds(40) };
            demoTimer.Tick += (_, _) => { Demo.Advance(demoClock.Elapsed); demoClock.Restart(); };
            demoClock.Restart(); demoTimer.Start();
        }
        else { Service = new(); Service.SetTarget(cameraTarget); }
        IsDemo = demo; Controller = new(Service);
    }
    public void ApplyCameraTarget(CameraTarget target)
    {
        if (IsCamDummy) return;
        if (IsDemo) cameraTarget = target;
        else Service.SetTarget(target);
    }
    public void SaveMapping(int button, string name, int number)
    {
        if (!PresetSettings.IsValidName(name) || !PresetSettings.IsValidNumber(number) || Numbers.Any(p => p.Key != button && p.Value == number))
            throw new ArgumentException(Texts.Preset_InvalidMapping);
        var updatedNames = new Dictionary<int, string>(Names) { [button] = name.Trim() };
        var updatedNumbers = new Dictionary<int, int>(Numbers) { [button] = number };
        if (!IsDemo)
        {
            PresetSettings.SaveConfiguration(updatedNames, updatedNumbers, ProfilePath(PresetSettings.FilePath), storedNameButtons);
            if (updatedNames[button] != PresetSettings.DefaultName(button)) storedNameButtons.Add(button);
        }
        (IsDemo ? demoNames : names)[button] = name.Trim();
        (IsDemo ? demoNumbers : numbers)[button] = number;
    }
    public void SaveAutomatic(AutomaticPositions value)
    {
        if (!AutomaticPositions.IsValid(value.StartPreset) || !AutomaticPositions.IsValid(value.ExitPreset)) throw new ArgumentException(Texts.Preset_InvalidPosition);
        if (!IsDemo) AutomaticPositions.Save(value, ProfilePath(AutomaticPositions.FilePath));
        if (IsDemo) demoAutomatic = value; else automatic = value;
    }
    private void StopDemoSimulation() { demoTimer?.Stop(); demoTimer = null; demoClock.Reset(); }
    public void Dispose() { StopDemoSimulation(); Controller.Dispose(); Service.Dispose(); demoClient?.Dispose(); }
}
