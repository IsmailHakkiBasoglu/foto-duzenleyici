using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Tests;

/// <summary>
/// Kullanıcının kendi makinelerinden örnek dosyalar (<c>testdata/formats/</c>, git'e girmez): her biri iki sistemde
/// açılmalı. RAW'larda algılayıcı en az 1024 piksel; adında "dikey" geçen dosya yönlü hâliyle dik olmalı (iPhone HEIC
/// gibi dosyalarda yön iki kez uygulanmasın).
/// </summary>
public class FormatSamplesTests
{
    internal static string? Folder
    {
        get
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "FotoDuzenleyici.sln")))
                {
                    var f = Path.Combine(d.FullName, "testdata", "formats");
                    return Directory.Exists(f) ? f : null;
                }
            return null;
        }
    }

    [FormatSamplesFact]
    public void EverySample_Decodes()
    {
        var problems = new List<string>();
        var files = Directory.GetFiles(Folder!).Where(f => !PathUtil.IsJunkFile(f) &&
            FileClassifier.Classify(f) is FileKind.Photo or FileKind.Raw).ToList();
        Assert.NotEmpty(files);
        foreach (var f in files)
        {
            var name = Path.GetFileName(f);
            var info = Scanner.ReadFile(f);
            var img = ImageDecoder.Decode(f, info.Orientation, 256, out var error);
            if (img is null) { problems.Add($"{name}: açılmadı ({error})"); continue; }
            if (FileClassifier.Classify(f) == FileKind.Raw && ImageDecoder.ReadSize(f) is { Width: < 1024 } s)
                problems.Add($"{name}: RAW boyutu {s.Width} px");
            if (name.Contains("dikey", StringComparison.OrdinalIgnoreCase) && img.Height <= img.Width)
                problems.Add($"{name}: dikey değil ({img.Width}×{img.Height}, yön {info.Orientation})");
        }
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
}

/// <summary><c>testdata/formats/</c> yoksa atlanır.</summary>
public sealed class FormatSamplesFactAttribute : FactAttribute
{
    public FormatSamplesFactAttribute()
    {
        if (FormatSamplesTests.Folder is null) Skip = "testdata/formats/ yok (örnek dosyalar git'e girmez)";
    }
}
