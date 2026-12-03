using System.Globalization;
using Avalonia;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Temadaki fırça; bulunamazsa gri.</summary>
static class ThemeBrush
{
    public static IBrush Get(string key)
    {
        var app = Application.Current;
        return app is not null && app.TryGetResource(key, app.ActualThemeVariant, out var v) && v is IBrush b ? b : Brushes.Gray;
    }
}

/// <summary>Bayt → "214,6 GB".</summary>
public sealed class BytesConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) => Format(System.Convert.ToInt64(value));
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;

    public static string Format(long b) => b switch
    {
        >= 1L << 30 => $"{b / (double)(1L << 30):N1} GB",
        >= 1L << 20 => $"{b / (double)(1L << 20):N1} MB",
        >= 1L << 10 => $"{b / 1024.0:N0} KB",
        _ => $"{b} B",
    };
}

/// <summary>Uzun yolu baştan kısaltır: dosya adı ve hedef klasör hep görünür. Parametre: en fazla karakter.</summary>
public sealed class PathTailConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c)
    {
        var s = value as string ?? "";
        var max = p is string ps && int.TryParse(ps, out var m) ? m : 70;
        return s.Length <= max ? s : "…" + s[^(max - 1)..];
    }
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>Değerin metni parametreye eşitse true; "!" ile başlayan parametre tersini verir (IsVisible için).</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c)
    {
        var param = p as string ?? "";
        bool not = param.StartsWith('!');
        if (not) param = param[1..];
        return string.Equals(value?.ToString(), param, StringComparison.Ordinal) ^ not;
    }
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>Enum ↔ RadioButton.IsChecked.</summary>
public sealed class EnumBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) => string.Equals(value?.ToString(), p as string, StringComparison.Ordinal);
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c)
    {
        var type = Nullable.GetUnderlyingType(t) ?? t;
        return value is true && p is string s && type.IsEnum ? Enum.Parse(type, s) : BindingOperations.DoNothing;
    }
}

/// <summary>null / boş / 0 / false / boş liste → false. "!" parametresi tersini verir (IsVisible için).</summary>
public sealed class HasValueConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c)
    {
        bool has = value switch
        {
            null => false,
            string s => s.Length > 0,
            bool b => b,
            int i => i != 0,
            long l => l != 0,
            System.Collections.ICollection col => col.Count > 0,
            _ => true,
        };
        return p as string == "!" ? !has : has;
    }
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) => value is not true;
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => value is not true;
}

/// <summary>Eylem → Türkçe ad.</summary>
public sealed class ActionNameConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) => value is PlanAction a ? PlanPreview.ActionName(a) : "";
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>
/// Adım çubuğu: değer = etkin adım (FlowStep), parametre = bu öğenin sırası (0..2; Apply 2 sayılır).
/// Geçmiş → başarı rengi, etkin → vurgu rengi, gelecek → soluk metin.
/// </summary>
public sealed class StepBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c)
    {
        int cur = Math.Min(value is FlowStep s ? (int)s : 0, 3);
        if (cur == 3) cur = 2;
        int me = int.Parse((string)p!);
        return ThemeBrush.Get(me < cur ? "SystemFillColorSuccessBrush" : me == cur ? "AccentTextFillColorPrimaryBrush" : "TextFillColorTertiaryBrush");
    }
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>(yapılan, toplam) → "%62".</summary>
public sealed class PercentConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> v, Type t, object? p, CultureInfo c)
    {
        var done = v.Count > 0 && v[0] is int d ? d : 0;
        var total = v.Count > 1 && v[1] is int tt ? tt : 0;
        return total == 0 ? "%0" : $"%{100 * done / total}";
    }
}

/// <summary>Çalışırken başlık.</summary>
public sealed class ApplyTitleConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) => value switch
    {
        ApplyMode.Resume => "Devam ediliyor",
        ApplyMode.Undo => "Geri alınıyor",
        _ => "Uygulanıyor",
    };
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>(Mode, Stopped, IsClean) → bitti başlığı.</summary>
public sealed class DoneTitleConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> v, Type t, object? p, CultureInfo c)
    {
        if (v.Count > 1 && v[1] is true) return "Durduruldu";
        if (v.Count > 0 && v[0] is ApplyMode.Undo) return "Geri alındı";
        return v.Count > 2 && v[2] is true ? "Temizlik bitti" : "Arşiv düzenlendi";
    }
}

/// <summary>
/// Zaman çizelgesi kutusu: vurgu rengi, opaklık 0,15 + 0,85 × yoğunluk; boş kutu soluk dolgu.
/// Parametre "fg": kutu metninin rengi (koyu kutuda beyaz).
/// </summary>
public sealed class HeatBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c)
    {
        var cell = value as TimelineCell;
        double i = cell?.Intensity ?? 0;
        if (p as string == "fg") return i > 0.55 ? Brushes.White : ThemeBrush.Get("TextFillColorPrimaryBrush");
        if (cell is null || cell.IsEmpty) return ThemeBrush.Get("ControlFillColorSecondaryBrush");
        var app = Application.Current;
        var accent = app is not null && app.TryGetResource("SystemAccentColor", app.ActualThemeVariant, out var v) && v is Color col
            ? col : Color.FromRgb(0x3B, 0x82, 0xF6);
        return new SolidColorBrush(accent, 0.15 + 0.85 * i);
    }
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>TimeSpan? → "~9 dk kaldı".</summary>
public sealed class EtaConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) => value is TimeSpan ts
        ? ts.TotalMinutes >= 1 ? $"~{Math.Ceiling(ts.TotalMinutes):N0} dk kaldı" : $"~{Math.Ceiling(ts.TotalSeconds):N0} sn kaldı"
        : "";
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>Arşiv → "→ D:\Arsiv\yyyy-MM" (sistemin ayırıcısıyla).</summary>
public sealed class MonthDirConverter : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) =>
        value is string s ? "→ " + s + Path.DirectorySeparatorChar + "yyyy-MM" : "";
    public object? ConvertBack(object? value, Type t, object? p, CultureInfo c) => BindingOperations.DoNothing;
}

/// <summary>Sistemin çöp kutusunun adı: Windows'ta Geri Dönüşüm Kutusu, Mac'te Çöp Sepeti.</summary>
/// <summary>Bağlamada <see cref="Words.Platform(string?)"/>: VM metni Mac'te Çöp Sepeti der.</summary>
public sealed class PlatformWordsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Words.Platform(value as string);
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public static class Words
{
    static bool Mac => OperatingSystem.IsMacOS();
    public static string ToBin => Mac ? "Çöp Sepeti'ne" : "Geri Dönüşüm Kutusu'na";
    public static string RecycleSourceOption => $"Kaynaktaki eski dosyalar {ToBin} alınsın (önerilir)";

    /// <summary>
    /// VM ve Core metinleri Windows'un çöp kutusunu anar; Mac'te ekrana ve iletişim kutularına Çöp Sepeti olarak
    /// çıkar (ekler ünlü uyumuyla). VM metinleri değişmez.
    /// </summary>
    public static string? Platform(string? text, bool mac)
    {
        if (!mac || text is null) return text;
        return text.Replace("Windows'un Geri Dönüşüm Kutusu", "Geri Dönüşüm Kutusu")
            .Replace("Geri Dönüşüm Kutusu'ndan", "Çöp Sepeti'nden")
            .Replace("Geri Dönüşüm Kutusu'na", "Çöp Sepeti'ne")
            .Replace("Geri Dönüşüm Kutusu'nu", "Çöp Sepeti'ni")
            .Replace("Geri Dönüşüm Kutusu'nda", "Çöp Sepeti'nde")
            .Replace("Geri Dönüşüm Kutusu", "Çöp Sepeti");
    }

    public static string? Platform(string? text) => Platform(text, Mac);

    /// <summary>Ay görünümünün alt şeridindeki düğme.</summary>
    public static string BinButton => Platform("Geri Dönüşüm Kutusu'na at", Mac)!;

    /// <summary>Klasörü dosya yöneticisinde aç.</summary>
    public static string OpenInFileManager => Mac ? "Finder'da aç" : "Gezgin'de aç";

    /// <summary>Görüntüleyicide dosyayı dosya yöneticisinde göster.</summary>
    public static string RevealInFileManager => Mac ? "Finder'da göster" : "Gezgin'de göster";
    public static string RevealFileTip => Mac ? "Finder'da dosyayı göster" : "Gezgin'de dosyayı göster";

    /// <summary>Tam ekran kısayolu: Windows'ta F11, Mac'te ⌃⌘F.</summary>
    public static string FullscreenTip => Mac ? "Tam ekran (⌃⌘F)" : "Tam ekran (F11)";

    /// <summary>İşaretleme tuşunun adı: Mac'te ⌫.</summary>
    public static string DeleteKey => Mac ? "⌫" : "Delete";
    public static string MarkedBanner => $"Atılacak · geri almak için {DeleteKey}";

    /// <summary>Gözden geçir ekranının alt notu (WPF metni; Mac'te Çöp Sepeti karşılığı).</summary>
    public static string BinNote => Mac
        ? "Dosyalar Çöp Sepeti'ne gider; oradan 'Geri Koy' ile dönebilirsin. Disk yeri, Çöp Sepeti'ni boşaltınca açılır."
        : "Dosyalar Windows'un Geri Dönüşüm Kutusu'na gider; oradan 'Geri yükle' ile dönebilirsin. Disk yeri, Geri Dönüşüm Kutusu'nu boşaltınca açılır.";

    public static string RejectRouteNote => Mac
        ? "\"_Ayiklananlar\" etiketli dosyalar Çöp Sepeti'ne gidemiyor (bu diskte çöp sepeti yok ya da dosya taşınamıyor). Silinmezler; zaman çizelgesi klasöründeki _Ayiklananlar klasörüne taşınırlar."
        : "\"_Ayiklananlar\" etiketli dosyalar Geri Dönüşüm Kutusu'na gidemiyor (bu sürücüde kutu yok, kutu kapalı ya da dosya kutudan büyük). Silinmezler; zaman çizelgesi klasöründeki _Ayiklananlar klasörüne taşınırlar.";
}
