using System.IO;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace CamDummy;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var application = new Application();
        var view = new PanoramaView();
        var window = new Window
        {
            Title = "CamDummy",
            Width = 900,
            Height = 535,
            MinWidth = 320,
            MinHeight = 210,
            Background = Brushes.Black,
            Content = new Image { Source = view.Image, Stretch = Stretch.Uniform }
        };

        using var listener = new HttpListener();
        listener.Prefixes.Add("http://localhost:8080/");
        try { listener.Start(); }
        catch (HttpListenerException error)
        {
            MessageBox.Show($"CamDummy could not listen on localhost:8080.\n\n{error.Message}",
                "CamDummy", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var camera = new VirtualCamera(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CamDummy", "presets.json"));
        var lastView = camera.GetView();
        view.Render(lastView);
        var timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        timer.Tick += (_, _) =>
        {
            var currentView = camera.GetView();
            if (currentView == lastView) return;
            view.Render(currentView);
            lastView = currentView;
        };
        window.Loaded += async (_, _) =>
        {
            timer.Start();
            await ReceiveCommands(listener, camera);
        };
        window.Closed += (_, _) =>
        {
            timer.Stop();
            listener.Close();
        };
        application.Run(window);
    }

    // The WPF dispatcher serializes commands with updates to the camera view.
    private static async Task ReceiveCommands(HttpListener listener, VirtualCamera camera)
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try { context = await listener.GetContextAsync(); }
            catch (Exception error) when (!listener.IsListening &&
                error is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            var request = context.Request;
            var url = request.Url;
            var response = context.Response;
            response.StatusCode = (int)(request.HttpMethod == "GET" &&
                url?.AbsolutePath == "/cgi-bin/ptzctrl.cgi" && camera.Apply(url.Query)
                    ? HttpStatusCode.OK : HttpStatusCode.BadRequest);
            response.ContentLength64 = 0;
            try { response.Close(); }
            catch (HttpListenerException) { /* The client disconnected before the response. */ }
        }
    }
}
