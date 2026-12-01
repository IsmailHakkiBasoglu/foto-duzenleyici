using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace FotoDuzenleyici.Core;

/// <summary>
/// macOS Çöp Sepeti: <c>NSFileManager trashItemAtURL:resultingItemURL:error:</c> (Finder'daki "Çöp Sepetine Taşı" ile
/// aynı; dosya "Geri Koy" ile döner). Hiçbir durumda silmez: çöpe gidemeyen dosya yerinde kalır ve false döner.
/// Ağ diskinde çöp yoktur (<see cref="CanRecycle"/> false: Ayıkla dosyayı <c>_Ayiklananlar</c>'a taşır).
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacTrash : IRecycleBin
{
    public static MacTrash Instance { get; } = new();
    MacTrash() { }

    public bool CanRecycle(string path, long size)
    {
        try { return new DriveInfo(Volumes.RootOf(path)).DriveType is not (DriveType.Network or DriveType.CDRom); }
        catch (Exception) { return true; } // bilinmiyor: Send yine de silmez
    }

    public bool Send(string path) => Send(path, out _);

    /// <param name="trashedPath">Çöp Sepeti'ndeki yeni yol (testler kendi dosyalarını oradan temizler).</param>
    internal bool Send(string path, out string? trashedPath)
    {
        trashedPath = null;
        try
        {
            if (!File.Exists(path) && !Directory.Exists(path)) return false;
            bool ok = ObjC.Trash(Path.GetFullPath(path), out trashedPath);
            return ok && !File.Exists(path) && !Directory.Exists(path);
        }
        catch (Exception) { return false; }
    }

    /// <summary>Objective-C çalışma zamanına en küçük köprü (yalnız çöpe atma için).</summary>
    static class ObjC
    {
        const string Lib = "/usr/lib/libobjc.A.dylib";
        static readonly object Init = new();
        static bool _loaded;

        [DllImport(Lib)] static extern IntPtr objc_getClass(string name);
        [DllImport(Lib)] static extern IntPtr sel_registerName(string name);
        [DllImport(Lib)] static extern IntPtr objc_autoreleasePoolPush();
        [DllImport(Lib)] static extern void objc_autoreleasePoolPop(IntPtr pool);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] static extern IntPtr Msg(IntPtr self, IntPtr sel);
        [DllImport(Lib, EntryPoint = "objc_msgSend")]
        static extern IntPtr MsgUtf8(IntPtr self, IntPtr sel, [MarshalAs(UnmanagedType.LPUTF8Str)] string s);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] static extern IntPtr MsgPtr(IntPtr self, IntPtr sel, IntPtr a);
        [DllImport(Lib, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        static extern bool MsgTrash(IntPtr self, IntPtr sel, IntPtr url, out IntPtr resultingUrl, out IntPtr error);
        [DllImport(Lib, EntryPoint = "objc_msgSend")] static extern IntPtr MsgUtf8Out(IntPtr self, IntPtr sel);

        public static bool Trash(string fullPath, out string? trashedPath)
        {
            trashedPath = null;
            lock (Init)
                if (!_loaded) { NativeLibrary.Load("/System/Library/Frameworks/Foundation.framework/Foundation"); _loaded = true; }
            var pool = objc_autoreleasePoolPush();
            try
            {
                var str = MsgUtf8(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), fullPath);
                var url = MsgPtr(objc_getClass("NSURL"), sel_registerName("fileURLWithPath:"), str);
                var fm = Msg(objc_getClass("NSFileManager"), sel_registerName("defaultManager"));
                if (str == IntPtr.Zero || url == IntPtr.Zero || fm == IntPtr.Zero) return false;
                if (!MsgTrash(fm, sel_registerName("trashItemAtURL:resultingItemURL:error:"), url, out var result, out _)) return false;
                if (result != IntPtr.Zero)
                {
                    var p = Msg(result, sel_registerName("path"));
                    var utf8 = p == IntPtr.Zero ? IntPtr.Zero : MsgUtf8Out(p, sel_registerName("UTF8String"));
                    trashedPath = utf8 == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(utf8);
                }
                return true;
            }
            finally { objc_autoreleasePoolPop(pool); }
        }
    }
}
