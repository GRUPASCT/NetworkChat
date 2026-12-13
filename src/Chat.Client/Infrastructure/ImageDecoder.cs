using System.IO;
using System.Windows.Media.Imaging;

namespace Chat.Client.Infrastructure;

public static class ImageDecoder
{
    public static (byte[]? Bytes, BitmapImage? Image) Decode(string base64)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64);
            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return (bytes, bitmap);
        }
        catch (Exception ex) when (ex is FormatException or NotSupportedException or IOException or InvalidOperationException)
        {
            return (null, null);
        }
    }
}
