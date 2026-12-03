using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;

namespace FotoDuzenleyici.Tests;

public class ImagesTests
{
    [AvaloniaFact]
    public void ToBitmap_PixelsMatch()
    {
        var img = new DecodedImage(2, 1, [1, 2, 3, 255, 4, 5, 6, 128]);
        var b = (WriteableBitmap)AvaloniaImages.ToBitmap(img)!;
        Assert.Equal(2, b.PixelSize.Width);
        using var fb = b.Lock();
        var bytes = new byte[8];
        System.Runtime.InteropServices.Marshal.Copy(fb.Address, bytes, 0, 8);
        Assert.Equal(new byte[] { 1, 2, 3, 255, 4, 5, 6, 128 }, bytes);
    }

    [AvaloniaFact]
    public void ToBitmap_SameObject_Cached()
    {
        var img = new DecodedImage(1, 1, [0, 0, 0, 255]);
        Assert.Same(AvaloniaImages.ToBitmap(img), AvaloniaImages.ToBitmap(img));
        Assert.Null(AvaloniaImages.ToBitmap(null));
    }
}
