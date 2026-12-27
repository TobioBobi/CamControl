using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace CamDummy;

internal readonly record struct CameraView(double Pan, double Tilt, double Zoom);

internal sealed class VirtualCamera
{
    private const double MaxTilt = Math.PI / 3;
    private const double MaxZoom = 4;
    private static readonly IReadOnlyDictionary<int, CameraView> DefaultPresets = new Dictionary<int, CameraView>
    {
        [1] = new(-2.3, 0, 1),
        [2] = new(-1.3, -0.15, 1.4),
        [3] = new(-0.5, 0.1, 1.8),
        [4] = new(0, 0, 1),
        [5] = new(0.65, -0.1, 1.5),
        [6] = new(1.45, 0.2, 2),
        [9] = new(2.5, 0, 1.2)
    };
    private readonly string presetsPath;
    private Dictionary<int, CameraView> savedPresets;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private TimeSpan lastUpdate;
    private double pan, tilt, zoom = 1;
    private int panDirection, tiltDirection, zoomDirection;

    public VirtualCamera(string presetsPath)
    {
        this.presetsPath = presetsPath;
        savedPresets = LoadPresets();
    }

    public CameraView GetView()
    {
        Advance();
        return new(pan, tilt, zoom);
    }

    public bool Apply(string query)
    {
        var parts = query.TrimStart('?').Split('&');
        if (parts.Length < 2 || parts[0] != "ptzcmd") return false;

        Advance();
        switch (parts[1])
        {
            case "left": (panDirection, tiltDirection) = (-1, 0); break;
            case "right": (panDirection, tiltDirection) = (1, 0); break;
            case "up": (panDirection, tiltDirection) = (0, 1); break;
            case "down": (panDirection, tiltDirection) = (0, -1); break;
            case "ptzstop": (panDirection, tiltDirection) = (0, 0); break;
            case "zoomin": zoomDirection = 1; break;
            case "zoomout": zoomDirection = -1; break;
            case "zoomstop": zoomDirection = 0; break;
            case "poscall":
                if (!TryReadPresetNumber(parts, out int recalled) ||
                    (!savedPresets.TryGetValue(recalled, out var view) &&
                     !DefaultPresets.TryGetValue(recalled, out view)))
                    return false;
                (pan, tilt, zoom) = (view.Pan, view.Tilt, view.Zoom);
                panDirection = tiltDirection = zoomDirection = 0;
                break;
            case "posset":
                return TryReadPresetNumber(parts, out int saved) && SavePreset(saved, new(pan, tilt, zoom));
            // Keep the existing acknowledgements until focus simulation is added.
            case "focusin":
            case "focusstop":
                break;
            default: return false;
        }
        return true;
    }

    private static bool TryReadPresetNumber(string[] parts, out int number)
    {
        number = 0;
        return parts.Length == 3 && int.TryParse(parts[2], out number) && IsValidPresetNumber(number);
    }

    // Match the camera preset numbers supported by CamControl.
    private static bool IsValidPresetNumber(int number) => number is >= 0 and <= 254 and not (>= 90 and <= 99);

    private Dictionary<int, CameraView> LoadPresets()
    {
        try
        {
            var stored = JsonSerializer.Deserialize<Dictionary<int, CameraView>>(File.ReadAllText(presetsPath));
            if (stored != null)
                return stored.Where(entry => IsValidPresetNumber(entry.Key) &&
                    entry.Value.Pan is >= -Math.Tau and <= Math.Tau &&
                    entry.Value.Tilt is >= -MaxTilt and <= MaxTilt &&
                    entry.Value.Zoom is >= 1 and <= MaxZoom).ToDictionary();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            // The built-in presets remain available if the saved file cannot be read.
        }
        return [];
    }

    private bool SavePreset(int number, CameraView view)
    {
        var updated = new Dictionary<int, CameraView>(savedPresets) { [number] = view };
        var temporaryPath = presetsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(presetsPath)!);
            try
            {
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(updated));
                File.Move(temporaryPath, presetsPath, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        savedPresets = updated;
        return true;
    }

    private void Advance()
    {
        var now = clock.Elapsed;
        double seconds = (now - lastUpdate).TotalSeconds;
        lastUpdate = now;
        pan = (pan + panDirection * seconds * Math.PI / 3) % Math.Tau;
        tilt = Math.Clamp(tilt + tiltDirection * seconds * Math.PI / 4, -MaxTilt, MaxTilt);
        zoom = Math.Clamp(zoom + zoomDirection * seconds * 1.5, 1, MaxZoom);
    }
}
