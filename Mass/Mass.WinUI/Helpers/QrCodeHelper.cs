using System.IO;
using Microsoft.UI.Xaml.Media.Imaging;
using QRCoder;

namespace Mass.WinUI.Helpers;

public static class QrCodeHelper
{
    public static BitmapImage GenerateQrCode(string url)
    {
        using QRCodeGenerator qRCodeGenerator = new();
        using var data = qRCodeGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        using var pngByteQRCode = new PngByteQRCode(data);
        var graphic = pngByteQRCode.GetGraphic(10);
        BitmapImage bitmapImage = new();
        using var stream = new MemoryStream(graphic);
        bitmapImage.SetSource(stream.AsRandomAccessStream());
        return bitmapImage;
    }
}
