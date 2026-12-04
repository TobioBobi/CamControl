using System.Windows;

namespace CamControl;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var localSession = e.Args.Contains("--camdummy", StringComparer.OrdinalIgnoreCase) ? CameraSession.ForCamDummy() : null;
        LanguageSettings.Initialize(localSession?.ProfilePath(LanguageSettings.FilePath));
        Theme.Initialize(localSession?.ProfilePath(AppearanceSettings.FilePath));
        bool demo = e.Args.Contains("--demo", StringComparer.OrdinalIgnoreCase);
        if (localSession == null && !demo && !CameraSettings.TryLoad(null, out _))
        {
            var welcome = new StartupChoiceDialog();
            if (welcome.ShowDialog() != true) { Shutdown(); return; }
            demo = welcome.UseDemo;
        }
        var main = new MainWindow(localSession ?? new CameraSession(demo));
        MainWindow = main;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();
    }
}
