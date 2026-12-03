using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using FotoDuzenleyici.Core;
using LibVLCSharp.Shared;

namespace FotoDuzenleyici.Desktop.Video;

/// <summary>
/// LibVLC karelerini belleğe alır: RV32 (BGRA), genişlik en çok <c>maxWidth</c> (oran korunur). VLC her kareyi
/// yönetilmeyen tampona yazar; gösterimde son kare kilit altında kopyalanır ve <see cref="Displayed"/> (VLC'nin
/// iş parçacığında) bildirilir. Arayüz kareyi <see cref="CopyTo"/> ile <see cref="WriteableBitmap"/>'e alır.
/// </summary>
public sealed class VlcFrames : IDisposable
{
    public const int DefaultMaxWidth = 1920;

    readonly int _maxWidth;
    readonly object _gate = new();
    // VLC'ye verilen geri çağrılar toplanmasın diye alanlarda.
    readonly MediaPlayer.LibVLCVideoFormatCb _format;
    readonly MediaPlayer.LibVLCVideoCleanupCb _cleanup;
    readonly MediaPlayer.LibVLCVideoLockCb _lock;
    readonly MediaPlayer.LibVLCVideoDisplayCb _display;
    IntPtr _buffer;
    byte[]? _latest;
    int _width, _height, _pitch, _count;

    public VlcFrames(int maxWidth = DefaultMaxWidth)
    {
        _maxWidth = Math.Max(16, maxWidth);
        _format = Format;
        _cleanup = Cleanup;
        _lock = Lock;
        _display = Display;
    }

    /// <summary>Gösterilen kare sayısı.</summary>
    public int Count => Volatile.Read(ref _count);

    /// <summary>Yeni kare hazır (VLC'nin iş parçacığında).</summary>
    public event Action? Displayed;

    public void Attach(MediaPlayer mp)
    {
        mp.SetVideoFormatCallbacks(_format, _cleanup);
        mp.SetVideoCallbacks(_lock, null, _display);
    }

    /// <summary>
    /// Kare düzeni: görünen boyut en çok <paramref name="maxWidth"/> genişlikte (oran korunur); tamponun satır genişliği
    /// (bayt) ve satır sayısı 32'nin katı. VLC'nin dönüştürücüsü hizalı yazar: hizasız tampon taşar (Windows'ta çökme).
    /// </summary>
    public static (int Width, int Height, int Pitch, int Lines) Layout(int width, int height, int maxWidth)
    {
        int w = width, h = height;
        if (w > maxWidth)
        {
            h = Math.Max(2, (int)Math.Round(h * (double)maxWidth / w));
            w = maxWidth;
        }
        return (w, h, Align(w * 4), Align(h));
    }

    static int Align(int n) => (n + 31) / 32 * 32;

    uint Format(ref IntPtr opaque, IntPtr chroma, ref uint width, ref uint height, ref uint pitches, ref uint lines)
    {
        Marshal.Copy("RV32"u8.ToArray(), 0, chroma, 4);
        if (width == 0 || height == 0) return 0;
        var l = Layout((int)width, (int)height, _maxWidth);
        lock (_gate)
        {
            Free();
            _buffer = Marshal.AllocHGlobal(l.Pitch * l.Lines);
            _width = l.Width; _height = l.Height; _pitch = l.Pitch;
            _latest = null;
        }
        width = (uint)l.Width;
        height = (uint)l.Height;
        pitches = (uint)l.Pitch;
        lines = (uint)l.Lines;
        return 1;
    }

    void Cleanup(ref IntPtr opaque)
    {
        lock (_gate) Free();
    }

    IntPtr Lock(IntPtr opaque, IntPtr planes)
    {
        Marshal.WriteIntPtr(planes, _buffer);
        return IntPtr.Zero;
    }

    void Display(IntPtr opaque, IntPtr picture)
    {
        lock (_gate)
        {
            if (_buffer == IntPtr.Zero) return;
            int size = _pitch * _height;
            if (_latest?.Length != size) _latest = new byte[size];
            Marshal.Copy(_buffer, _latest, 0, size);
        }
        Interlocked.Increment(ref _count);
        Displayed?.Invoke();
    }

    void Free()
    {
        if (_buffer == IntPtr.Zero) return;
        Marshal.FreeHGlobal(_buffer);
        _buffer = IntPtr.Zero;
    }

    /// <summary>Son kare (saydamlık dolu); henüz kare yoksa null.</summary>
    public DecodedImage? Snapshot()
    {
        lock (_gate)
        {
            if (_latest is null) return null;
            var bgra = new byte[_width * _height * 4];
            for (int y = 0; y < _height; y++) Buffer.BlockCopy(_latest, y * _pitch, bgra, y * _width * 4, _width * 4);
            for (int i = 3; i < bgra.Length; i += 4) bgra[i] = 255; // RV32'nin dördüncü baytı dolgu
            return new DecodedImage(_width, _height, bgra);
        }
    }

    /// <summary>Son kareyi resme kopyalar; boyut değiştiyse yeni resim kurulur. Kare yoksa resim değişmez.</summary>
    public WriteableBitmap? CopyTo(WriteableBitmap? bmp)
    {
        lock (_gate)
        {
            if (_latest is null) return bmp;
            if (bmp is null || bmp.PixelSize.Width != _width || bmp.PixelSize.Height != _height)
                bmp = new WriteableBitmap(new PixelSize(_width, _height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
            using var fb = bmp.Lock();
            for (int y = 0; y < _height; y++)
                Marshal.Copy(_latest, y * _pitch, fb.Address + y * fb.RowBytes, _width * 4);
            return bmp;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            Free();
            _latest = null;
        }
    }
}
