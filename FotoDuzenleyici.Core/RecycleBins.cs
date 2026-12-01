namespace FotoDuzenleyici.Core;

/// <summary>Bu sistemin çöp kutusu: Windows'ta Geri Dönüşüm Kutusu, macOS'ta Çöp Sepeti.</summary>
public static class RecycleBins
{
    public static IRecycleBin Current =>
        OperatingSystem.IsWindows() ? WindowsRecycleBin.Instance
        : OperatingSystem.IsMacOS() ? MacTrash.Instance
        : throw new PlatformNotSupportedException("Bu sistemde çöp kutusu desteklenmiyor");
}
