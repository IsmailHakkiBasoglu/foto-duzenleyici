using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Tests;

/// <summary>
/// Aynı dosya Windows ve Mac'te aynı hash'i ve aynı kalite puanını vermeli (Hedef 3). Beklenen değerler Mac'te ölçüldü;
/// CI'da Windows aynı değerleri vermezse çözücüler iki sistemde farklı çalışıyor demektir. Değer değiştirilmez, sebep aranır.
/// </summary>
public class CrossPlatformHashTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_xp_" + Guid.NewGuid().ToString("N"));
    public CrossPlatformHashTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string Put(string name, byte[] bytes)
    {
        var p = Path.Combine(_tmp, name);
        File.WriteAllBytes(p, bytes);
        return p;
    }

    static string Heic => Path.Combine(AppContext.BaseDirectory, "Data", "kucuk.heic");

    public static TheoryData<string, string, double, double> Cases => new()
    {
        // ad, hash (onaltılık), netlik, ortalama parlaklık
        { "desen-1600", "0231616003030301", 169.685, 130.242 },
        { "desen-800-q60", "0231617003030301", 402.809, 130.201 },
        { "heic", "78783674B8B89C04", 441.23, 112.288 },
    };

    string PathOf(string name) => name switch
    {
        "desen-1600" => Put("a.jpg", TestImages.PatternJpeg(1600, 1200, seed: 7)),
        "desen-800-q60" => Put("b.jpg", TestImages.PatternJpeg(800, 600, seed: 7, quality: 60)),
        _ => Heic,
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void SameHashAndQuality_OnEverySystem(string name, string hash, double sharpness, double meanLuma)
    {
        var p = PathOf(name);
        var print = ImageHasher.Print(p, 1, out var e1);
        Assert.True(print.HasValue, e1);
        var q = QualityMeter.Measure(p, 1, out var e2);
        Assert.True(q.HasValue, e2);

        Assert.Equal(hash, print!.Value.Hash.ToString("X16"));
        Assert.Equal(sharpness, Math.Round(q!.Value.Sharpness, 3));
        Assert.Equal(meanLuma, Math.Round(q.Value.MeanLuma, 3));
    }
}
