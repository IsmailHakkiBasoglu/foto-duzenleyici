namespace FotoDuzenleyici.Tests;

/// <summary>Yalnız Windows'ta koşar (Geri Dönüşüm Kutusu, kabuk küçük resmi); öbür sistemlerde atlanır.</summary>
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute() { if (!OperatingSystem.IsWindows()) Skip = "Yalnız Windows"; }
}

/// <summary>Yalnız macOS'ta koşar (Çöp Sepeti); öbür sistemlerde atlanır.</summary>
public sealed class MacFactAttribute : FactAttribute
{
    public MacFactAttribute() { if (!OperatingSystem.IsMacOS()) Skip = "Yalnız macOS"; }
}
