using Avalonia.Input;
using FotoDuzenleyici.Desktop.Shell;

namespace FotoDuzenleyici.Tests;

public class KeyMapTests
{
    [Fact]
    public void Back_IsDelete_OnlyOnMac()
    {
        Assert.True(KeyMap.IsDelete(Key.Back, KeyModifiers.None, mac: true));
        Assert.False(KeyMap.IsDelete(Key.Back, KeyModifiers.None, mac: false));
        Assert.True(KeyMap.IsDelete(Key.Delete, KeyModifiers.None, mac: false));
        Assert.True(KeyMap.IsDelete(Key.Delete, KeyModifiers.None, mac: true));
    }

    [Fact]
    public void CtrlMetaF_IsFullscreen_OnMac()
    {
        Assert.True(KeyMap.IsFullscreen(Key.F, KeyModifiers.Control | KeyModifiers.Meta, mac: true));
        Assert.False(KeyMap.IsFullscreen(Key.F, KeyModifiers.Control | KeyModifiers.Meta, mac: false));
        Assert.False(KeyMap.IsFullscreen(Key.F, KeyModifiers.None, mac: true));
    }

    [Fact]
    public void F11_IsFullscreen_Everywhere()
    {
        Assert.True(KeyMap.IsFullscreen(Key.F11, KeyModifiers.None, mac: true));
        Assert.True(KeyMap.IsFullscreen(Key.F11, KeyModifiers.None, mac: false));
    }

    [Fact]
    public void CommandModifier()
    {
        Assert.Equal(KeyModifiers.Meta, KeyMap.CommandModifier(mac: true));
        Assert.Equal(KeyModifiers.Control, KeyMap.CommandModifier(mac: false));
    }
}
