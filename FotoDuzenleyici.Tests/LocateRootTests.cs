using System.Text.Json;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Günlüğün kaynak klasörü bu bilgisayarda yok: "Bu klasör bu bilgisayarda nerede?" sorusu.</summary>
public class LocateRootTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_locate_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public LocateRootTests()
    {
        Directory.CreateDirectory(_tmp);
        var bin = Path.Combine(_tmp, "_cop");
        Directory.CreateDirectory(bin);
        _f.Recycle = p => File.Move(p, Path.Combine(bin, Guid.NewGuid().ToString("N")));
    }

    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    string P(params string[] parts) => Path.Combine([_tmp, .. parts]);

    /// <summary>A/Kamera → A/Arsiv düzenlenir; sonra A, B olur ve günlük "öbür makinede yazılmış" gibi görünür.</summary>
    async Task<string> OrganizeThenMove()
    {
        Directory.CreateDirectory(P("A", "Kamera"));
        File.WriteAllText(P("A", "Kamera", "a.pdf"), "AAAA");
        File.WriteAllText(P("A", "Kamera", "b.pdf"), "BB");
        var items = new[] { "a.pdf", "b.pdf" }.Select(n => new PlanItem
        {
            File = new MediaFile { Path = P("A", "Kamera", n), Size = 1, Kind = FileKind.Pdf },
            Action = PlanAction.Move, TargetDir = P("A", "Arsiv", "2024-03"), TargetName = n,
        }).ToList();
        var journal = P("A", "Arsiv", "_Gunluk", "islem-1.jsonl");
        var run = new ApplyStepViewModel(_f.Services, P("A", "Arsiv"));
        await run.RunAsync(items, journal, recycle: true, roots: [P("A", "Kamera")]);
        Assert.Equal(2, run.Result!.Done);

        Directory.Move(P("A"), P("B"));
        journal = P("B", "Arsiv", "_Gunluk", "islem-1.jsonl");
        var lines = File.ReadAllLines(journal);
        var h = JsonSerializer.Deserialize<JournalHeader>(lines[0])!;
        lines[0] = JsonSerializer.Serialize(h with { Roots = [h.Roots[0] with { Path = @"Q:\FdArsiv" }, h.Roots[1] with { Path = @"Q:\FdKamera" }] });
        File.WriteAllLines(journal, lines);
        return journal;
    }

    [Fact]
    public async Task Undo_MissingSourceRoot_AsksPicker_AndUndoes()
    {
        var journal = await OrganizeThenMove();
        _f.Folders.Next.Enqueue(P("B", "Kamera"));
        var vm = new ApplyStepViewModel(_f.Services, P("B", "Arsiv"));

        await vm.UndoAsync(journal);

        Assert.Equal(2, vm.Result!.Done);
        Assert.Equal("AAAA", File.ReadAllText(P("B", "Kamera", "a.pdf")));
        Assert.Empty(vm.Errors);
    }

    [Fact]
    public async Task Undo_MissingSourceRoot_PickerCancelled_ReportsNotFound()
    {
        var journal = await OrganizeThenMove();
        var vm = new ApplyStepViewModel(_f.Services, P("B", "Arsiv"));

        await vm.UndoAsync(journal);

        Assert.Equal(0, vm.Result!.Done);
        Assert.Contains(@"Bu bilgisayarda bulunamadı, atlandı: Q:\FdKamera", vm.Errors);
        Assert.True(File.Exists(P("B", "Arsiv", "2024-03", "a.pdf")));
    }

    /// <summary>Kaynak disk takılı değilken yarım işten vazgeçildi: arşiv yeni işe açılır, disk gelince dosya yine geri alınır.</summary>
    [Fact]
    public async Task Abandon_StartedRow_RootMissing_NotAskedAgain_StillUndoable()
    {
        var journal = await OrganizeThenMove();
        File.WriteAllLines(journal, File.ReadAllLines(journal)[..^1]); // b.pdf: çöpe gitti, sonucu yazılamadı
        Assert.Single(Executor.FindUnfinished(P("B", "Arsiv")));

        Executor.Abandon(journal);
        Assert.Empty(Executor.FindUnfinished(P("B", "Arsiv")));

        _f.Folders.Next.Enqueue(P("B", "Kamera"));
        var vm = new ApplyStepViewModel(_f.Services, P("B", "Arsiv"));
        await vm.UndoAsync(journal);
        Assert.Equal(2, vm.Result!.Done);
        Assert.Equal("BB", File.ReadAllText(P("B", "Kamera", "b.pdf")));
    }
}
