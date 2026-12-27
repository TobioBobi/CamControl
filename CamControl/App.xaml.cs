using System.Windows;

namespace CamControl;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        bool demo = e.Args.Contains("--demo", StringComparer.OrdinalIgnoreCase);
        bool camDummy = e.Args.Contains("--camdummy", StringComparer.OrdinalIgnoreCase);
#if DEBUG
        // Keep existing Debug launches safe for local development.
        camDummy |= !demo;
#endif
        LanguageSettings.Initialize(camDummy ? CameraSession.CamDummyProfilePath(LanguageSettings.FilePath) : null);
        Theme.Initialize(camDummy ? CameraSession.CamDummyProfilePath(AppearanceSettings.FilePath) : null);
        var camDummySession = camDummy ? CameraSession.ForCamDummy() : null;
        if (camDummySession == null && !demo && !CameraSettings.TryLoad(null, out _))
        {
            var welcome = new StartupChoiceDialog();
            if (welcome.ShowDialog() != true) { Shutdown(); return; }
            demo = welcome.UseDemo;
        }
        var main = new MainWindow(camDummySession ?? new CameraSession(demo));
        MainWindow = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();
    }
}
