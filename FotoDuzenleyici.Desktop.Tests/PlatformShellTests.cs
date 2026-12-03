using FotoDuzenleyici.Desktop.Shell;

namespace FotoDuzenleyici.Tests;

public class PlatformShellTests
{
    [Fact]
    public void Reveal_Mac()
    {
        var (file, args) = PlatformShell.Reveal("/Users/a/b c.jpg", mac: true);
        Assert.Equal("open", file);
        Assert.Equal(["-R", "/Users/a/b c.jpg"], args);
    }

    [Fact]
    public void Reveal_Windows()
    {
        var (file, args) = PlatformShell.Reveal(@"D:\Arsiv\b c.jpg", mac: false);
        Assert.Equal("explorer.exe", file);
        Assert.Equal([@"/select,""D:\Arsiv\b c.jpg"""], args);
    }

    [Fact]
    public void OpenFolder_BothSystems()
    {
        Assert.Equal("open /Users/a", Join(PlatformShell.OpenFolder("/Users/a", mac: true)));
        Assert.Equal(@"explorer.exe ""D:\A b""", Join(PlatformShell.OpenFolder(@"D:\A b", mac: false)));
    }

    [Fact]
    public void OpenFile_Mac_UsesOpen()
    {
        Assert.Equal("open /x/a.mov", Join(PlatformShell.OpenFile("/x/a.mov", mac: true)!.Value));
        Assert.Null(PlatformShell.OpenFile(@"D:\a.mov", mac: false)); // Windows: kabuğun varsayılanı (UseShellExecute)
    }

    static string Join((string File, string[] Args) c) => c.File + " " + string.Join(" ", c.Args);
}
