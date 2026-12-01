using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.App.Shell;

/// <summary>Çekirdeğin <see cref="DecodedImage"/>'ı → WPF görüntüsü. Aynı nesne bir kez çevrilir (zayıf önbellek).</summary>
static class WpfImages
{
    static readonly ConditionalWeakTable<DecodedImage, BitmapSource> Cache = new();

    public static BitmapSource? ToBitmap(DecodedImage? img)
    {
        if (img is null) return null;
        return Cache.GetValue(img, i =>
        {
            var b = BitmapSource.Create(i.Width, i.Height, 96, 96, PixelFormats.Bgra32, null, i.Bgra, i.Width * 4);
            b.Freeze();
            return b;
        });
    }

    /// <summary>Video küçük resmi: Windows kabuğu.</summary>
    public static DecodedImage? VideoThumb(string path, int size) => ShellThumbnail.Get(path, size);
}

/// <summary>XAML'de <c>{Binding Thumb, Converter={StaticResource Img}}</c>.</summary>
sealed class DecodedImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        WpfImages.ToBitmap(value as DecodedImage);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
