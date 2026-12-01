using FotoDuzenleyici.Core;

namespace FotoDuzenleyici.Tests;

/// <summary>Windows ve Mac'te aynı davranan yol yardımcıları.</summary>
public class PathUtilTests
{
    static readonly char S = Path.DirectorySeparatorChar;

    [Fact]
    public void IsUnder_SiblingPrefix_False() =>
        Assert.False(PathUtil.IsUnder(TestPaths.Abs("Arsiv2", "a.jpg"), TestPaths.Abs("Arsiv")));

    [Fact]
    public void IsUnder_Child_True() =>
        Assert.True(PathUtil.IsUnder(TestPaths.Abs("Arsiv", "2026-01", "a.jpg"), TestPaths.Abs("Arsiv")));

    [Fact]
    public void IsUnder_SameDir_True() =>
        Assert.True(PathUtil.IsUnder(TestPaths.Abs("Arsiv"), TestPaths.Abs("Arsiv") + S));

    [Fact]
    public void IsUnder_CaseInsensitive() =>
        Assert.True(PathUtil.IsUnder(TestPaths.Abs("ARSIV", "a.jpg"), TestPaths.Abs("arsiv")));

    [Fact]
    public void WithTrailingSeparator_Idempotent()
    {
        var once = PathUtil.WithTrailingSeparator(TestPaths.Abs("Arsiv"));
        Assert.EndsWith(S.ToString(), once);
        Assert.Equal(once, PathUtil.WithTrailingSeparator(once));
        Assert.False(once.EndsWith($"{S}{S}"));
    }

    [WindowsFact]
    public void Normalize_ForwardSlashOnWindows() =>
        Assert.Equal(@"D:\Arsiv\2026-01", PathUtil.Normalize("D:/Arsiv/2026-01/"));

    [Fact]
    public void Normalize_TrimsTrailingSeparator() =>
        Assert.Equal(TestPaths.Abs("Arsiv"), PathUtil.Normalize(TestPaths.Abs("Arsiv") + S));

    [Theory]
    [InlineData("._IMG_0001.JPG", true)]   // exFAT diskte Mac'in bıraktığı AppleDouble eki
    [InlineData(".DS_Store", true)]
    [InlineData("IMG_0001.JPG", false)]
    [InlineData("_Tekrarlar", false)]
    public void IsJunkFile(string name, bool junk) =>
        Assert.Equal(junk, PathUtil.IsJunkFile(Path.Combine(TestPaths.Abs("Arsiv"), name)));

    [MacFact]
    public void SkipDirectory_DotFolder_OnMac()
    {
        var root = Path.Combine(Path.GetTempPath(), "fd_pu_" + Guid.NewGuid().ToString("N"));
        var dot = Directory.CreateDirectory(Path.Combine(root, ".Trashes")).FullName;
        var normal = Directory.CreateDirectory(Path.Combine(root, "2026-01")).FullName;
        try
        {
            Assert.True(PathUtil.SkipDirectory(dot, File.GetAttributes(dot)));
            Assert.False(PathUtil.SkipDirectory(normal, File.GetAttributes(normal)));
        }
        finally { Directory.Delete(root, true); }
    }

    [MacFact]
    public void SkipDirectory_Symlink_OnMac()
    {
        var root = Path.Combine(Path.GetTempPath(), "fd_pu_" + Guid.NewGuid().ToString("N"));
        var target = Directory.CreateDirectory(Path.Combine(root, "gercek")).FullName;
        var link = Path.Combine(root, "baglanti");
        Directory.CreateSymbolicLink(link, target);
        try { Assert.True(PathUtil.SkipDirectory(link, File.GetAttributes(link))); }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void WithTrailingSeparator_Root_IsRoot()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        Assert.Equal(root, PathUtil.WithTrailingSeparator(root));
    }

    [WindowsFact]
    public void WithTrailingSeparator_DriveRoot() => Assert.Equal(@"E:\", PathUtil.WithTrailingSeparator(@"E:\"));
}
