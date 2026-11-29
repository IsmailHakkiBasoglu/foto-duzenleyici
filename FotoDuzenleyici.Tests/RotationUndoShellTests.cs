using System.Globalization;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Kabuğun Geri Al'ı döndürme günlüğünü tanır: Düzenle akışına gitmeden yönleri geri koyar.</summary>
public class RotationUndoShellTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_rus_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public RotationUndoShellTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
    }

    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    string Journal => RotationJournal.NewPath(_root, new DateTime(2026, 11, 30, 9, 0, 0));

    string Rotated(string name, int to = 6)
    {
        var p = Path.Combine(_root, name);
        File.WriteAllBytes(p, TestMedia.Jpeg("Canon", new DateTime(2026, 8, 1), orientation: 1));
        Assert.Null(OrientationWriter.Write(p, 1, to));
        RotationJournal.Append(Journal, new RotationEntry(p, OrientationWriter.Check(p).Offset, 1, to, DateTime.UtcNow));
        return p;
    }

    [Fact]
    public async Task Undo_RotationJournal_RestoresAndInforms()
    {
        var p = Rotated("a.jpg");
        var vm = new ShellViewModel(_f.Services);
        var page = vm.CurrentPage;
        _f.Files.Journal = Journal;

        await vm.UndoCommand.ExecuteAsync(null);

        Assert.Equal(1, OrientationWriter.Check(p).Current);
        Assert.Contains(_f.Dialogs.Asked, a => a == "Geri Al: Bu günlükteki 1 döndürme geri alınsın mı?");
        Assert.Contains(_f.Dialogs.Infos, i => i == "Geri Al: 1 fotoğrafın yönü geri alındı");
        Assert.IsNotType<OrganizeFlowViewModel>(vm.CurrentPage);
        Assert.Same(page, vm.CurrentPage);
    }

    [Fact]
    public async Task Undo_RotationJournal_Declined_NothingChanges()
    {
        var p = Rotated("a.jpg");
        var vm = new ShellViewModel(_f.Services);
        _f.Files.Journal = Journal;
        _f.Dialogs.Answer = false;
        await vm.UndoCommand.ExecuteAsync(null);
        Assert.Equal(6, OrientationWriter.Check(p).Current);
        Assert.Empty(_f.Dialogs.Infos);
    }

    [Fact]
    public async Task Undo_RotationJournal_SkippedListed()
    {
        var p = Rotated("a.jpg");
        Assert.Null(OrientationWriter.Write(p, 6, 3)); // dışarıda değişmiş
        var vm = new ShellViewModel(_f.Services);
        _f.Files.Journal = Journal;
        await vm.UndoCommand.ExecuteAsync(null);
        var info = Assert.Single(_f.Dialogs.Infos);
        Assert.StartsWith("Geri Al: 0 fotoğrafın yönü geri alındı\nAtlananlar: a.jpg: ", info);
    }

    [Fact]
    public async Task Undo_RotationJournal_RecountsOpenTimeline()
    {
        Rotated("a.jpg");
        var vm = new ShellViewModel(_f.Services);
        ((HomeViewModel)vm.CurrentPage).StartTimelineCommand.Execute(null);
        var t = Assert.IsType<TimelineViewModel>(vm.CurrentPage);
        _f.Files.Journal = Journal;
        await vm.UndoCommand.ExecuteAsync(null);
        Assert.Same(t, vm.CurrentPage);
    }

    [Fact]
    public async Task Undo_InitialDir_FallsBackToTimelineFolder()
    {
        _f.Settings.Stored.LastTimelineFolder = _root;
        var vm = new ShellViewModel(_f.Services);
        _f.Files.Journal = null;
        await vm.UndoCommand.ExecuteAsync(null);
        Assert.Equal(Path.Combine(_root, "_Gunluk"), _f.Files.InitialDir);
    }
}
