using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace FotoDuzenleyici.Core;

/// <summary>
/// Gezgin'in kullandığı küçük resim (IShellItemImageFactory). Çözücünün açamadığı videolar için: Windows'ta codec'i
/// olan her video. Kendi STA iş parçacığında çalışır; hata, codec yokluğu ya da dosya yoksa null döner, asla atmaz.
/// HBITMAP pikselleri GDI ile (GetDIBits) okunur, WPF gerekmez.
/// </summary>
[SupportedOSPlatform("windows")]
public static class ShellThumbnail
{
    const int SIIGBF_BIGGERSIZEOK = 0x1;
    const int SIIGBF_THUMBNAILONLY = 0x8; // yalnız gerçek küçük resim: simge gelmesin, yer tutucu gösterilsin

    public static DecodedImage? Get(string path, int size)
    {
        if (!File.Exists(path)) return null;
        DecodedImage? result = null;
        var t = new Thread(() => result = GetOnSta(path, size)) { IsBackground = true, Name = "Kabuk küçük resmi" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        return t.Join(TimeSpan.FromSeconds(15)) ? result : null;
    }

    static DecodedImage? GetOnSta(string path, int size)
    {
        IntPtr hbmp = IntPtr.Zero;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out var factory) != 0 || factory is null) return null;
            try
            {
                if (factory.GetImage(new NativeSize { Cx = size, Cy = size }, SIIGBF_BIGGERSIZEOK | SIIGBF_THUMBNAILONLY, out hbmp) != 0
                    || hbmp == IntPtr.Zero) return null;
                return Read(hbmp);
            }
            finally { Marshal.ReleaseComObject(factory); }
        }
        catch (Exception) { return null; }
        finally { if (hbmp != IntPtr.Zero) DeleteObject(hbmp); }
    }

    /// <summary>HBITMAP → 32 bit BGRA, yukarıdan aşağı satırlar. Kabuk küçük resmi opaktır: alfa 255 yapılır.</summary>
    static DecodedImage? Read(IntPtr hbmp)
    {
        if (GetObject(hbmp, Marshal.SizeOf<BITMAP>(), out var bm) == 0 || bm.bmWidth <= 0 || bm.bmHeight <= 0) return null;
        int w = bm.bmWidth, h = Math.Abs(bm.bmHeight);
        var info = new BITMAPINFOHEADER
        {
            biSize = Marshal.SizeOf<BITMAPINFOHEADER>(), biWidth = w, biHeight = -h, // eksi: yukarıdan aşağı
            biPlanes = 1, biBitCount = 32, biCompression = 0,
        };
        var px = new byte[w * h * 4];
        IntPtr dc = GetDC(IntPtr.Zero);
        try { if (GetDIBits(dc, hbmp, 0, (uint)h, px, ref info, 0) == 0) return null; }
        finally { ReleaseDC(IntPtr.Zero, dc); }
        for (int i = 3; i < px.Length; i += 4) px[i] = 255;
        return new DecodedImage(w, h, px);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct NativeSize { public int Cx, Cy; }

    [StructLayout(LayoutKind.Sequential)]
    struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public IntPtr bmBits; }

    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight; public ushort biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(NativeSize size, int flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory? ppv);

    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
    [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int c, out BITMAP bm);
    [DllImport("gdi32.dll")]
    static extern int GetDIBits(IntPtr hdc, IntPtr hbmp, uint start, uint lines, [Out] byte[] bits, ref BITMAPINFOHEADER bmi, uint usage);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
}
