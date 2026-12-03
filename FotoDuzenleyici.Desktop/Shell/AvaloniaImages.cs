using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Çekirdeğin <see cref="DecodedImage"/>'ı → Avalonia görüntüsü. Aynı nesne bir kez çevrilir (zayıf önbellek).</summary>
public static class AvaloniaImages
{
    static readonly ConditionalWeakTable<DecodedImage, WriteableBitmap> Cache = new();

    public static Bitmap? ToBitmap(DecodedImage? img) => img is null ? null : Cache.GetValue(img, Create);

    static WriteableBitmap Create(DecodedImage i)
    {
        var b = new WriteableBitmap(new PixelSize(i.Width, i.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using var fb = b.Lock();
        int row = i.Width * 4;
        for (int y = 0; y < i.Height; y++)
            Marshal.Copy(i.Bgra, y * row, fb.Address + y * fb.RowBytes, row);
        return b;
    }

    /// <summary>Video küçük resmi (LibVLC); testler değiştirebilir.</summary>
    public static Func<string, int, DecodedImage?> VideoThumb { get; set; } = Video.VlcThumbnails.Get;
}

/// <summary>XAML'de <c>{Binding Thumb, Converter={StaticResource Img}}</c>.</summary>
public sealed class DecodedImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        AvaloniaImages.ToBitmap(value as DecodedImage);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
