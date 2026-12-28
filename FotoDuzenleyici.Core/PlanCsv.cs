using System.Text;

namespace FotoDuzenleyici.Core;

/// <summary>Planı Excel'in açabileceği CSV olarak yazar (noktalı virgül, UTF-8 BOM).</summary>
public static class PlanCsv
{
    /// <summary>
    /// Komut satırı raporu. Var olan dosyanın üzerine yalnız o da aynı başlıklı bir raporsa yazılır (aynı komut yinelenebilsin);
    /// yanlış yazılmış bir yol fotoğrafı ya da günlüğü ezmesin.
    /// </summary>
    /// <returns>false: orada başka bir dosya var, dokunulmadı.</returns>
    public static bool TryWriteReport(string path, string content)
    {
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(content)).ToArray();
        if (File.Exists(path))
        {
            var header = bytes.AsSpan(0, Array.IndexOf(bytes, (byte)'\n') + 1);
            var start = new byte[header.Length];
            using (var fs = File.OpenRead(path))
                if (fs.ReadAtLeast(start, start.Length, throwOnEndOfStream: false) < start.Length || !header.SequenceEqual(start)) return false;
            File.WriteAllBytes(path, bytes);
            return true;
        }
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        file.Write(bytes);
        return true;
    }

    public static void Write(Plan plan, string path)
    {
        var sb = new StringBuilder("Eylem;Kaynak;Hedef;Tarih;TarihKaynagi;Kamera;Not\n");
        foreach (var i in plan.Items)
            sb.AppendLine($"{i.Action};{i.File.Path};{i.TargetPath};{i.File.Taken:yyyy-MM-dd HH:mm:ss};{i.File.DateSource};{i.File.Source};{i.Note}");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
