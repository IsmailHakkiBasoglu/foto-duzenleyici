# Foto Düzenleyici

[Türkçe](README.md) · **English**

A Windows and macOS desktop app that gathers photos and videos from scattered folders into `Year-Month` folders by
**capture date** (EXIF / video metadata) and finds files with identical content.

> The app's interface is currently in **Turkish** only. The installer offers Turkish and English.

```
2026-01\
  2026-01-Foto\   (optional: 2026-01-Foto\2026-01-Fuji, 2026-01-Canon …)
  2026-01-Raw\
  2026-01-Video\
  2026-01-Pdf\
_Tekrarlar\       (exact duplicates)
```

When a camera card is inserted while the app is open, an **Import** bar appears at the top of the window: it starts an
organize run with the card as source and the last archive as destination. Files already in the archive are not copied
again, and the files on the card stay where they are.

**Gelen kutusu yap…** ("Make an inbox") on the home screen turns a folder (Downloads, the folder your phone syncs to) into
an inbox: while the app is open, photos and videos arriving there are filed into the archive without asking. You confirm
once and can turn it off with one click; every run can be undone (undoing turns the inbox off).

## Installation

**Windows:** download one of the two packages from the [Releases](../../releases) page. You don't need .NET or anything else.

- **`FotoDuzenleyici-Setup-x.y.z.exe`** (recommended): double-click it. First you choose *just for me* (no
  admin rights needed) or *for all users*. Optional: a desktop shortcut, **Open with Foto Düzenleyici** in the
  folder and drive right-click menu (on Windows 11 under *Show more options*; the folder you open is
  preselected on the home screen and becomes the source in Organize or the folder to clean in Clean), and
  adding the command-line tool (`fotoduzenle`) to PATH. To update, install the new Setup.exe over the old
  one; your settings are kept. When uninstalling you are asked whether to delete the settings too (default:
  keep). Installing or uninstalling never touches your photos or the journals in your archive.
- **`FotoDuzenleyici-win-x64.zip`** (portable): extract it to a folder and double-click `FotoDuzenleyici.exe`.
  The `libvlc` folder next to it is needed for video playback; if you move the exe, move the folder too.

**Mac:** the app is built on your own Mac, see [Building from source](#building-from-source).

The app never connects to the internet, not even to check for updates.

> If Windows shows *"Windows protected your PC"* or an "unknown publisher" warning: *More info → Run anyway*.
> (The app is not digitally signed yet.)

The app opens on the **home screen** (Ana ekran). **Organize** (Düzenle) runs in four steps: *Folders → Scan
and review → Confirm → Applying / Done*. In *Scan and review* the left menu lets you go through
**Duplicates** (Yinelenenler: choose which copy to keep), **Similar** (Benzerler: same frame, downscaled copy,
burst shots) and **Flawed** (Kusurlu: blurry / dark). Your decisions are applied to the plan when you move on
to Confirm.

**Clean** (Temizle) uses the same steps but does not move files into date folders: it moves duplicates,
similar and flawed shots in the selected folders into an `_Ayiklananlar` folder inside that folder (no
copying, no deleting). You can mark "preferred folders for duplicates"; Undo puts everything back. After
checking `_Ayiklananlar` you can delete the folder yourself.

**Timeline** (Zaman çizelgesi) shows the photos in the selected folder as a year × month table: how many
photos each month has and which months are empty. There are two ways to count: **From folder names** for an
organized archive (`Year-Month` folders, takes seconds) and **From capture date** for an unorganized folder
(each file's EXIF date is read). Photo / Raw / Video / All filter. The table only reads.

The timeline opens on the **Gallery**: all months in one long grid, newest first, with month headers. Grab
the **time bar** on the right edge and drag to jump between years; a label shows which month you're in.
**Triage ▶** (Ayıkla) on a month header opens that month in the month view below. Files are read once and
remembered while the app is open; if you changed something in Explorer, press **Rescan** (Yeniden tara).
**Table** shows the year × month table. With **Stack bursts** (Serileri topla) on, burst shots taken seconds apart
with the same camera show as one tile with a "×12" badge.

Double-click a tile (or press Enter) to open the **viewer**: move with ← →, zoom with the mouse wheel, F11 for full
screen. **I** opens the info panel: capture date, camera, lens, settings, size, folder; if the photo has GPS, **Open
in map** (Haritada aç) shows the location in your browser. If there is a RAW pair, Space switches between JPG and
RAW; on a burst frame ↑ ↓ moves within the burst. Videos play here (for formats Windows can't open: "Open with the
default app"). **R** / **Shift+R** rotate, **M** mirrors (JPEG only; see Safety below). Delete marks the photo
"discard"; when you close the viewer the **Review** screen opens, and files go to the Recycle Bin only if you
confirm there.

Clicking a month opens the **month view**: that month's photos as thumbnails, either as a **Grid** split by
day or a **Calendar** split by week. **Triage ▶** (Ayıkla) shows the photos one by one in the viewer: move with ← →,
Delete or dragging the image left marks it "discard", dragging right says "keep". When a JPG is discarded its
RAW pair goes with it; **Keep RAW** leaves the RAW in place. Marked files are listed on the **Review** screen
(Gözden geçir), and only when you confirm there are they sent to the Windows **Recycle Bin** (restore them
from there with "Restore"). Files the bin can't take (USB stick, SD card, network drive, file larger than the
bin) are not deleted; they are moved to `_Ayiklananlar\Ayikla` and can be undone with Undo. Back on the
timeline, that month's count updates without recounting. "Open in Explorer" is in the ⋯ menu.

## Safety

- Organize, Clean and Triage **never change** file contents: EXIF/GPS/video metadata stays as it is.
- Rotating / mirroring in the viewer changes only the JPEG's orientation tag (2 bytes); capture date, GPS, all other
  metadata and the file dates are kept. A rotated photo no longer counts as an exact duplicate of its unrotated copy.
  Every rotation is written to `_Gunluk` and can be undone with **Undo**.
- Every file is first copied, verified with SHA-256, and its created/modified dates are preserved; only then
  is the original sent to the **Recycle Bin** (no permanent deletion).
- No existing file at the destination is ever overwritten. On a name clash a date is added.
- Every operation is written to a journal; **Undo** moves files back. Journals store paths relative to the archive:
  an operation done on one computer (Windows or Mac) on an external disk can be undone, or resumed if it was
  interrupted, on the other. If a source folder is not on that computer, the app asks where it is. No file in the
  chosen folder is ever overwritten; a file to be moved or copied whose size does not match the plan is left
  untouched. Undo puts copies back into the chosen folder, so pick the right one.
- On a disk this computer cannot write to (NTFS disks are read-only on a Mac), Organize, Clean, Triage, rotation
  and Undo warn before starting; the gallery and viewer still work. To write from both systems, **exFAT** is
  recommended.
- A **Confirm** screen is always shown before applying: what will be done, free space, and a check for
  unfinished operations.

## Building from source

Requires the .NET 10 SDK. `dotnet test` runs on Windows and macOS. To start the app on either system:

```bash
dotnet run --project FotoDuzenleyici.Desktop
```

Video plays through LibVLC; its libraries come from a NuGet package.

**The Mac app** (Apple Silicon, macOS 14 or later) is built on your own Mac; there is no ready-made Mac download:

```bash
./publish.sh         # dist/mac/Foto Düzenleyici.app and dist/mac/fotoduzenle (command line)
```

Drag `Foto Düzenleyici.app` to the **Applications** folder in Finder. Repeat the same steps for a new version; settings
are kept. macOS asks for permission on first access to Desktop / Documents / Downloads and external disks, and may ask
again after a rebuild. To call the command-line tool from anywhere, copy `fotoduzenle` to a folder on your PATH (e.g.
`/usr/local/bin`).

**Samples from your own cameras:** put one file from each camera and phone (RAW, HEIC, JPG …) into `testdata/formats/`
(ignored by git). The tests check that each one decodes, and that a file whose name contains `dikey` ("portrait",
e.g. `iphone-dikey.heic`) comes out upright. Without the folder this test is skipped.

```powershell
dotnet test
./publish.ps1        # dist\FotoDuzenleyici-win-x64.zip and (if Inno Setup 6 is installed) dist\FotoDuzenleyici-Setup-x.y.z.exe
```

The installer script is `installer\FotoDuzenleyici.iss`; `installer\test-install.ps1` silently installs,
checks and uninstalls the Setup.exe (GitHub Actions runs it on every push; if you run it on your own PC it
uninstalls the installed Foto Düzenleyici).

## Project structure

- `FotoDuzenleyici.Core` – scanning, date reading, duplicate finding, planning, safe applying
- `FotoDuzenleyici.ViewModels` – screen logic (no WPF, tested): home screen and Organize flow
- `FotoDuzenleyici.Desktop` – user interface (Avalonia), Windows and macOS
- `FotoDuzenleyici.App` – the old WPF interface; no longer packaged, to be removed once the new one has been tried on both systems
- `FotoDuzenleyici.Cli` – command-line tool (`fotoduzenle.exe`); touches no files unless `--apply` is given, undoes with `--undo <journal>`
- `FotoDuzenleyici.Tests` – unit tests

## Plans and changes (in Turkish)

- [YOL_HARITASI.md](YOL_HARITASI.md) – what's done and what's next
- [CHANGELOG.md](CHANGELOG.md) – changes per release

Metadata reading: [MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet) (Apache-2.0).
Image decoding: [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT); [libheif](https://github.com/strukturag/libheif)
(LGPL-3.0) and [LibRaw](https://www.libraw.org/) (LGPL-2.1 / CDDL-1.0) inside [Magick.NET](https://github.com/dlemstra/Magick.NET) /
ImageMagick (Apache-2.0).
User interface: [Avalonia](https://github.com/AvaloniaUI/Avalonia) (MIT). Video: [LibVLC](https://www.videolan.org/vlc/libvlc.html)
and [LibVLCSharp](https://github.com/videolan/libvlcsharp) (LGPL-2.1).

This project was developed with the help of Claude (Anthropic).
