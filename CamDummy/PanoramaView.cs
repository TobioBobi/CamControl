using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CamDummy;

internal sealed class PanoramaView
{
    private const int Width = 800;
    private const int Height = 450;
    private const double DefaultHorizontalFieldOfView = 85 * Math.PI / 180;
    private readonly int sourceWidth;
    private readonly int sourceHeight;
    private readonly byte[] panorama;
    private readonly byte[] frame = new byte[Width * Height * 4];

    public WriteableBitmap Image { get; } = new(Width, Height, 96, 96, PixelFormats.Bgr32, null);

    public PanoramaView()
    {
        var resource = Application.GetResourceStream(new Uri("Assets/Room.jpg", UriKind.Relative));
        using var stream = resource.Stream;
        var bitmap = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var source = new FormatConvertedBitmap(bitmap, PixelFormats.Bgr32, null, 0);
        sourceWidth = source.PixelWidth;
        sourceHeight = source.PixelHeight;
        panorama = new byte[sourceWidth * sourceHeight * 4];
        source.CopyPixels(panorama, sourceWidth * 4, 0);
    }

    public void Render(CameraView view)
    {
        var (sinPan, cosPan) = Math.SinCos(view.Pan);
        var (sinTilt, cosTilt) = Math.SinCos(view.Tilt);
        double pixelSize = 2 * Math.Tan(DefaultHorizontalFieldOfView / 2) / (Width * view.Zoom);
        int pixel = 0;
        for (int row = 0; row < Height; row++)
        {
            // A ray leaves the camera through each pixel on a flat image plane.
            double up = ((Height - 1) / 2.0 - row) * pixelSize;
            double forward = cosTilt - up * sinTilt;
            double y = sinTilt + up * cosTilt;
            for (int column = 0; column < Width; column++, pixel += 4)
            {
                double right = (column - (Width - 1) / 2.0) * pixelSize;
                double x = forward * sinPan + right * cosPan;
                double z = forward * cosPan - right * sinPan;
                double longitude = Math.Atan2(x, z);
                double latitude = Math.Atan2(y, Math.Sqrt(x * x + z * z));
                double sourceX = (longitude / Math.Tau + 0.5) * sourceWidth - 0.5;
                double sourceY = (0.5 - latitude / Math.PI) * sourceHeight - 0.5;
                Sample(pixel, sourceX, Math.Clamp(sourceY, 0, sourceHeight - 1));
            }
        }
        Image.WritePixels(new Int32Rect(0, 0, Width, Height), frame, Width * 4, 0);
    }

    private void Sample(int pixel, double x, double y)
    {
        int left = (int)Math.Floor(x);
        int top = (int)y;
        double horizontal = x - left;
        double vertical = y - top;
        int right = (left + 1) % sourceWidth;
        left = (left + sourceWidth) % sourceWidth;
        int bottom = Math.Min(top + 1, sourceHeight - 1);
        int topLeft = (top * sourceWidth + left) * 4;
        int topRight = (top * sourceWidth + right) * 4;
        int bottomLeft = (bottom * sourceWidth + left) * 4;
        int bottomRight = (bottom * sourceWidth + right) * 4;
        for (int channel = 0; channel < 3; channel++)
        {
            double upper = Lerp(panorama[topLeft + channel], panorama[topRight + channel], horizontal);
            double lower = Lerp(panorama[bottomLeft + channel], panorama[bottomRight + channel], horizontal);
            frame[pixel + channel] = (byte)Lerp(upper, lower, vertical);
        }
    }

    private static double Lerp(double a, double b, double amount) => a + (b - a) * amount;
}
