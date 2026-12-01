using System.Globalization;
using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Yön tablosu ve JPEG yön etiketinin yerinde (2 bayt) yazılması.</summary>
public class OrientationTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "fd_ori_" + Guid.NewGuid().ToString("N"));

    public OrientationTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        foreach (var f in Directory.Exists(_dir) ? Directory.GetFiles(_dir) : [])
            File.SetAttributes(f, FileAttributes.Normal);
        try { Directory.Delete(_dir, true); } catch { }
    }

    string Put(string name, byte[] bytes)
    {
        var p = Path.Combine(_dir, name);
        File.WriteAllBytes(p, bytes);
        return p;
    }

    static readonly DateTime Taken = new(2026, 8, 14, 17, 32, 8);

    string Jpeg(int? orientation = 1, bool bigEndian = false, string? xmp = null, string name = "a.jpg") =>
        Put(name, TestMedia.Jpeg("FUJIFILM", Taken, model: "X-T5", subSec: "42", orientation: orientation,
            bigEndian: bigEndian, xmp: xmp));

    // ── Compose ──────────────────────────────────────────────────

    [Theory]
    [InlineData(1, 6)] [InlineData(6, 3)] [InlineData(3, 8)] [InlineData(8, 1)]
    [InlineData(2, 7)] [InlineData(7, 4)] [InlineData(4, 5)] [InlineData(5, 2)]
    public void Compose_AllValues(int from, int right)
    {
        Assert.Equal(right, Orientation.Compose(from, OrientOp.RotateRight));
        Assert.Equal(from, Orientation.Compose(right, OrientOp.RotateLeft));
        int mirror = from switch { 1 => 2, 2 => 1, 3 => 4, 4 => 3, 5 => 6, 6 => 5, 7 => 8, _ => 7 };
        Assert.Equal(mirror, Orientation.Compose(from, OrientOp.MirrorHorizontal));
    }

    [Fact]
    public void Compose_FourRightsIdentity()
    {
        for (int o = 1; o <= 8; o++)
        {
            int x = o;
            for (int i = 0; i < 4; i++) x = Orientation.Compose(x, OrientOp.RotateRight);
            Assert.Equal(o, x);
        }
    }

    [Fact]
    public void Compose_MirrorTwiceIdentity()
    {
        for (int o = 1; o <= 8; o++)
            Assert.Equal(o, Orientation.Compose(Orientation.Compose(o, OrientOp.MirrorHorizontal), OrientOp.MirrorHorizontal));
    }

    [Fact]
    public void SwapsAxes_FiveToEight()
    {
        Assert.False(Orientation.SwapsAxes(1));
        Assert.False(Orientation.SwapsAxes(4));
        Assert.True(Orientation.SwapsAxes(5));
        Assert.True(Orientation.SwapsAxes(8));
    }

    // ── Check ────────────────────────────────────────────────────

    [Fact]
    public void Check_PlainJpeg_Ok()
    {
        var c = OrientationWriter.Check(Jpeg());
        Assert.True(c.Ok, c.Reason);
        Assert.Equal(1, c.Current);
        Assert.True(c.Offset > 0);
    }

    [Fact]
    public void Check_NoTag_Refuses()
    {
        var c = OrientationWriter.Check(Jpeg(orientation: null));
        Assert.False(c.Ok);
        Assert.Equal("Bu dosyada yön etiketi yok", c.Reason);
    }

    [Fact]
    public void Check_Xmp_Refuses()
    {
        var c = OrientationWriter.Check(Jpeg(xmp: "<x:xmpmeta><rdf:Description tiff:Orientation=\"1\"/></x:xmpmeta>"));
        Assert.False(c.Ok);
        Assert.Equal("Bu dosyada XMP yön bilgisi var", c.Reason);
    }

    [Fact]
    public void Check_XmpWithoutOrientation_Ok() =>
        Assert.True(OrientationWriter.Check(Jpeg(xmp: "<x:xmpmeta><rdf:Description xmp:Rating=\"3\"/></x:xmpmeta>")).Ok);

    [Fact]
    public void Check_NotJpeg_Refuses()
    {
        var p = Put("a.png", TestImages.TinyPng(false));
        var c = OrientationWriter.Check(p);
        Assert.False(c.Ok);
        Assert.Equal("Yalnız JPEG döndürülebilir", c.Reason);
    }

    [Fact]
    public void Check_ReadOnly_Refuses()
    {
        var p = Jpeg();
        File.SetAttributes(p, FileAttributes.ReadOnly);
        var c = OrientationWriter.Check(p);
        Assert.False(c.Ok);
        Assert.Equal("Dosya salt okunur", c.Reason);
    }

    // ── Write ────────────────────────────────────────────────────

    void AssertOnlyTwoBytes(string p, byte[] before, long offset)
    {
        var after = File.ReadAllBytes(p);
        Assert.Equal(before.Length, after.Length);
        var diff = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).ToList();
        Assert.InRange(diff.Count, 1, 2);
        Assert.All(diff, i => Assert.InRange(i, offset, offset + 1));
    }

    [Fact]
    public void Write_LittleEndian_PatchesTwoBytes()
    {
        var p = Jpeg();
        var before = File.ReadAllBytes(p);
        long off = OrientationWriter.Check(p).Offset;
        Assert.Null(OrientationWriter.Write(p, 1, 6));
        AssertOnlyTwoBytes(p, before, off);
        Assert.Equal(6, OrientationWriter.Check(p).Current);
    }

    [Fact]
    public void Write_BigEndian_PatchesTwoBytes()
    {
        var p = Jpeg(bigEndian: true);
        var before = File.ReadAllBytes(p);
        var c = OrientationWriter.Check(p);
        Assert.True(c.Ok, c.Reason);
        Assert.True(c.BigEndian);
        Assert.Null(OrientationWriter.Write(p, 1, 6));
        AssertOnlyTwoBytes(p, before, c.Offset);
        Assert.Equal(6, OrientationWriter.Check(p).Current);
        Assert.Equal(6, Scanner.ReadFile(p).Orientation);
    }

    [Fact]
    public void Write_KeepsFileTimes()
    {
        var p = Jpeg();
        var t = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetCreationTimeUtc(p, t);
        File.SetLastWriteTimeUtc(p, t);
        Assert.Null(OrientationWriter.Write(p, 1, 8));
        Assert.Equal(t, File.GetCreationTimeUtc(p));
        Assert.Equal(t, File.GetLastWriteTimeUtc(p));
    }

    [Fact]
    public void Write_ExpectedMismatch_Refuses()
    {
        var p = Jpeg();
        var before = File.ReadAllBytes(p);
        Assert.NotNull(OrientationWriter.Write(p, 6, 3));
        Assert.Equal(before, File.ReadAllBytes(p));
    }

    [Fact]
    public void Write_LockedFile_FailsUnchanged()
    {
        var p = Jpeg();
        var before = File.ReadAllBytes(p);
        using (new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.NotNull(OrientationWriter.Write(p, 1, 6));
        Assert.Equal(before, File.ReadAllBytes(p));
    }

    [Fact]
    public void Write_VerifyFails_RestoresInPlace_NoTruncation()
    {
        var p = Jpeg();
        var before = File.ReadAllBytes(p);
        var t = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(p, t);
        OrientationWriter.VerifyForTest = (_, _, _) => false;
        try
        {
            var err = OrientationWriter.Write(p, 1, 6);
            Assert.Equal("Doğrulama tutmadı; dosya eski hâline döndürüldü", err);
        }
        finally { OrientationWriter.VerifyForTest = null; }
        Assert.Equal(before, File.ReadAllBytes(p));
        Assert.Equal(t, File.GetLastWriteTimeUtc(p));
    }

    [WindowsFact]
    public void Write_ReaderHoldsFileBriefly_RetriesAndSucceeds()
    {
        var p = Jpeg();
        var reader = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var release = Task.Run(async () => { await Task.Delay(150); reader.Dispose(); });
        Assert.Null(OrientationWriter.Write(p, 1, 6));
        release.Wait();
        Assert.Equal(6, OrientationWriter.Check(p).Current);
    }

    [Fact]
    public void Write_NoTag_Refuses()
    {
        var p = Jpeg(orientation: null);
        var before = File.ReadAllBytes(p);
        Assert.NotNull(OrientationWriter.Write(p, 1, 6));
        Assert.Equal(before, File.ReadAllBytes(p));
    }

    [Fact]
    public void Write_MetadataStillReadable()
    {
        var p = Jpeg();
        var a = Scanner.ReadFile(p);
        Assert.Null(OrientationWriter.Write(p, 1, 6));
        var b = Scanner.ReadFile(p);
        Assert.Equal(a.Make, b.Make);
        Assert.Equal(a.Model, b.Model);
        Assert.Equal(a.Taken, b.Taken);
        Assert.Equal(a.SubSec, b.SubSec);
        Assert.Equal(6, b.Orientation);
    }
}
