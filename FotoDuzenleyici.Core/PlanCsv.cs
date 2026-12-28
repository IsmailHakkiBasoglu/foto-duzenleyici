using System.Text;

namespace FotoDuzenleyici.Core;

/// <summary>Planı Excel'in açabileceği CSV olarak yazar (noktalı virgül, UTF-8 BOM).</summary>
public static class PlanCsv
{
    /// <summary>
    /// Komut satırı raporu. Var olan hiçbir dosyanın üzerine yazılmaz (eski rapora not eklenmiş olabilir): ad doluysa
    /// -2, -3… eklenir.
    /// </summary>
    /// <returns>Yazılan dosya.</returns>
    public static string WriteReport(string path, string content)
    {
        var stem = Path.Combine(Path.GetDirectoryName(path) ?? "", Path.GetFileNameWithoutExtension(path));
        for (int i = 1; ; i++)
        {
            var p = i == 1 ? path : $"{stem}-{i}{Path.GetExtension(path)}";
            if (Path.Exists(p)) continue;
            FileStream fs;
            try { fs = new FileStream(p, FileMode.CreateNew, FileAccess.Write); }
            catch (IOException) when (Path.Exists(p)) { continue; } // bu arada başkası açtı
            using (var w = new StreamWriter(fs, new UTF8Encoding(true))) w.Write(content);
            return p;
        }
    }

    public static void Write(Plan plan, string path)
    {
        var sb = new StringBuilder("Eylem;Kaynak;Hedef;Tarih;TarihKaynagi;Kamera;Not\n");
        foreach (var i in plan.Items)
            sb.AppendLine($"{i.Action};{i.File.Path};{i.TargetPath};{i.File.Taken:yyyy-MM-dd HH:mm:ss};{i.File.DateSource};{i.File.Source};{i.Note}");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
