using System.Diagnostics;

namespace CamDummy;

internal readonly record struct CameraView(double Pan, double Tilt, double Zoom);

internal sealed class VirtualCamera
{
    private const double MaxTilt = Math.PI / 3;
    private const double MaxZoom = 4;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private TimeSpan lastUpdate;
    private double pan, tilt, zoom = 1;
    private int panDirection, tiltDirection, zoomDirection;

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
            // Keep the existing acknowledgements until preset and focus simulation is added.
            case "focusin":
            case "focusstop":
            case "poscall":
            case "posset":
                break;
            default: return false;
        }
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
