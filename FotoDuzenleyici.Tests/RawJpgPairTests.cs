using FotoDuzenleyici.Core;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>RAW + JPG eşleri: adları hep eş kalır, ayıklanan karenin RAW'ı istenirse onunla gider.</summary>
public class RawJpgPairTests
{
    static readonly DateTime T = new(2026, 1, 3, 10, 15, 0);

    static MediaFile F(string path, DateTime? taken = null) => new()
    {
        Path = path,
        Kind = FileClassifier.Classify(path),
        Taken = taken ?? T, DateSource = DateSource.Exif, Source = "Fuji", SourceFromExif = true,
    };

    static Plan Build(IReadOnlyList<MediaFile> files, PlanOptions? opt = null,
        IReadOnlyDictionary<MediaFile, MediaFile>? similarOf = null, List<DuplicateGroup>? dups = null) =>
        Planner.Build(files, dups ?? new List<DuplicateGroup>(), opt ?? new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out") }, similarOf);

    static PlanItem Of(Plan p, MediaFile f) => p.Items.Single(i => i.File == f);

    [Fact]
    public void Groups_FindsRawAndJpgWithSameStemInSameFolder()
    {
        var jpg = F(TestPaths.W(@"C:\x\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\x\dscf0001.RAF"));
        var other = F(TestPaths.W(@"C:\y\DSCF0001.RAF")); var lone = F(TestPaths.W(@"C:\x\DSCF0002.JPG"));
        var groups = RawJpgPairs.Groups(new[] { raf, other, lone, jpg });
        var g = Assert.Single(groups);
        Assert.Equal(new[] { jpg, raf }, g); // önce fotoğraf
    }

    [Theory]
    [InlineData(@"Z:\out\2026-01\2026-01-Raw\", @"Z:\out\2026-01\2026-01-Foto\")]
    [InlineData(@"Z:\out\2026-01\2026-01-Raw\2026-01-Fuji\", @"Z:\out\2026-01\2026-01-Foto\2026-01-Fuji\")]
    public void Groups_InOrganizedArchive_PairsRawFolderWithSiblingFotoFolder(string rawDir, string fotoDir)
    {
        var jpg = F(TestPaths.W(fotoDir) + "DSCF0001.JPG"); var raf = F(TestPaths.W(rawDir) + "DSCF0001.RAF");
        var g = Assert.Single(RawJpgPairs.Groups(new[] { raf, jpg }));
        Assert.Equal(new[] { jpg, raf }, g);
    }

    [Fact]
    public void OrganizedPair_InSeparateFolders_Rerun_StaysInPlace()
    {
        var jpg = F(TestPaths.W(@"Z:\out\2026-01\2026-01-Foto\2026-01-03 DSCF0001.JPG"));
        var raf = F(TestPaths.W(@"Z:\out\2026-01\2026-01-Raw\2026-01-03 DSCF0001.RAF"));
        var p = Build(new[] { jpg, raf }, new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out"), RenameWithDate = true });
        Assert.All(p.Items, i => Assert.Equal(PlanAction.AlreadyInPlace, i.Action));
    }

    [Fact]
    public void JpgCollides_RawFollowsSameName()
    {
        var first = F(TestPaths.W(@"C:\a\DSCF0001.JPG"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var p = Build(new[] { first, jpg, raf });
        Assert.Equal("DSCF0001.JPG", Of(p, first).TargetName);
        Assert.Equal("2026-01-03 DSCF0001.JPG", Of(p, jpg).TargetName);
        Assert.Equal("2026-01-03 DSCF0001.RAF", Of(p, raf).TargetName);
    }

    [Fact]
    public void RawCollides_JpgFollowsSameName()
    {
        var first = F(TestPaths.W(@"C:\a\DSCF0001.RAF"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var p = Build(new[] { first, jpg, raf });
        Assert.Equal("2026-01-03 DSCF0001.JPG", Of(p, jpg).TargetName);
        Assert.Equal("2026-01-03 DSCF0001.RAF", Of(p, raf).TargetName);
    }

    [Fact]
    public void SeparateRawFolder_DifferentFolders_SameName()
    {
        var first = F(TestPaths.W(@"C:\a\DSCF0001.RAF"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var p = Build(new[] { first, jpg, raf }, new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out"), SeparateRawFolder = true });
        Assert.Equal(TestPaths.W(@"Z:\out\2026-01\2026-01-Foto"), Of(p, jpg).TargetDir);
        Assert.Equal(TestPaths.W(@"Z:\out\2026-01\2026-01-Raw"), Of(p, raf).TargetDir);
        Assert.Equal("2026-01-03 DSCF0001.JPG", Of(p, jpg).TargetName);
        Assert.Equal("2026-01-03 DSCF0001.RAF", Of(p, raf).TargetName);
    }

    [Fact]
    public void PairWithSlightlyDifferentDates_StaysInSameMonth()
    {
        // JPG ayın son saniyesinde, RAW bir sonraki ayın ilk saniyesinde yazılmış olsa da ayrılmaz.
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG"), new DateTime(2026, 1, 31, 23, 59, 59));
        var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"), new DateTime(2026, 2, 1, 0, 0, 0));
        var p = Build(new[] { jpg, raf });
        static string Month(PlanItem i) => Path.GetRelativePath(TestPaths.W(@"Z:\out"), i.TargetDir).Split(Path.DirectorySeparatorChar)[0];
        Assert.Equal("2026-01", Month(Of(p, jpg)));
        Assert.Equal("2026-01", Month(Of(p, raf)));
    }

    [Fact]
    public void OrganizedPair_Rerun_StaysInPlace()
    {
        var dir = TestPaths.W(@"Z:\out\2026-01\2026-01-Foto\");
        var jpg = F(dir + "2026-01-03 DSCF0001 Fuji.JPG"); var raf = F(dir + "2026-01-03 DSCF0001 Fuji.RAF");
        var p = Build(new[] { jpg, raf },
            new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out"), RenameWithDate = true, AppendSourceToName = true, SeparateRawFolder = false });
        Assert.All(p.Items, i => Assert.Equal(PlanAction.AlreadyInPlace, i.Action));
    }

    [Fact]
    public void ReleasedPair_BothGoToSimilar_WithSameName()
    {
        var keep = F(TestPaths.W(@"C:\b\DSCF0002.JPG"));
        var first = F(TestPaths.W(@"C:\a\DSCF0001.JPG"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var p = Build(new[] { keep, first, jpg, raf }, new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out") },
            new Dictionary<MediaFile, MediaFile> { [jpg] = keep, [raf] = keep, [first] = keep });
        Assert.Equal(PlanAction.Similar, Of(p, jpg).Action);
        Assert.Equal(PlanAction.Similar, Of(p, raf).Action);
        Assert.Contains("_Benzerler", Of(p, raf).TargetDir);
        Assert.Equal(Path.GetFileNameWithoutExtension(Of(p, jpg).TargetName), Path.GetFileNameWithoutExtension(Of(p, raf).TargetName));
        Assert.NotEqual("DSCF0001.JPG", Of(p, jpg).TargetName); // first ile çakıştı
    }

    [Fact]
    public void ReleasedJpgOnly_RawStaysAsMove()
    {
        var keep = F(TestPaths.W(@"C:\b\DSCF0002.JPG"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var p = Build(new[] { keep, jpg, raf }, similarOf: new Dictionary<MediaFile, MediaFile> { [jpg] = keep });
        Assert.Equal(PlanAction.Similar, Of(p, jpg).Action);
        Assert.Equal(PlanAction.Move, Of(p, raf).Action);
    }

    [Fact]
    public void DuplicateJpg_DoesNotDragItsRaw()
    {
        var orig = F(TestPaths.W(@"C:\a\DSCF0001.JPG"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var dups = new List<DuplicateGroup> { new() { Keeper = orig, Copies = new() { jpg } } };
        var p = Build(new[] { orig, jpg, raf }, dups: dups);
        Assert.Equal(PlanAction.Duplicate, Of(p, jpg).Action);
        Assert.Equal(PlanAction.Move, Of(p, raf).Action);
        Assert.Equal("DSCF0001.RAF", Of(p, raf).TargetName);
    }

    [Fact]
    public void UnreleasedRaws_ReturnsRawWithItsPhoto()
    {
        var keep = F(TestPaths.W(@"C:\b\DSCF0002.JPG"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var lone = F(TestPaths.W(@"C:\b\DSCF0003.JPG"));
        var files = new[] { keep, jpg, raf, lone };

        var extra = RawJpgPairs.UnreleasedRaws(files, new HashSet<MediaFile> { jpg, lone });
        var (raw, photo) = Assert.Single(extra);
        Assert.Same(raf, raw);
        Assert.Same(jpg, photo);

        Assert.Empty(RawJpgPairs.UnreleasedRaws(files, new HashSet<MediaFile> { jpg, raf }));
        Assert.Empty(RawJpgPairs.UnreleasedRaws(files, new HashSet<MediaFile>()));
    }

    // --- _Kusurlu ---

    [Fact]
    public void Flawed_GoesToKusurluMonthFolder()
    {
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG"));
        var p = Planner.Build(new[] { jpg }, new List<DuplicateGroup>(), new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out") },
            flawed: new HashSet<MediaFile> { jpg });
        Assert.Equal(PlanAction.Flawed, Of(p, jpg).Action);
        Assert.Equal(TestPaths.W(@"Z:\out\_Kusurlu\2026-01"), Of(p, jpg).TargetDir);
        Assert.Equal("Kusurlu kare", Of(p, jpg).Note);
    }

    [Fact]
    public void FileAlreadyInKusurlu_StaysInPlace()
    {
        var f = F(TestPaths.W(@"Z:\out\_Kusurlu\2026-01\DSCF0001.JPG"));
        var p = Build(new[] { f });
        Assert.Equal(PlanAction.AlreadyInPlace, Of(p, f).Action);
        Assert.Equal(f.Path, Of(p, f).TargetPath);
    }

    [Fact]
    public void Priority_DuplicateBeatsSimilarBeatsFlawed()
    {
        var orig = F(TestPaths.W(@"C:\a\X.JPG")); var copy = F(TestPaths.W(@"C:\b\X.JPG"));
        var keep = F(TestPaths.W(@"C:\b\K.JPG")); var both = F(TestPaths.W(@"C:\b\Y.JPG"));
        var dups = new List<DuplicateGroup> { new() { Keeper = orig, Copies = new() { copy } } };
        var p = Planner.Build(new[] { orig, copy, keep, both }, dups, new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out") },
            new Dictionary<MediaFile, MediaFile> { [copy] = keep, [both] = keep }, new HashSet<MediaFile> { copy, both });
        Assert.Equal(PlanAction.Duplicate, Of(p, copy).Action);
        Assert.Equal(PlanAction.Similar, Of(p, both).Action);
    }

    [Fact]
    public void FlawedPair_RawAndJpgGoTogether_SameName()
    {
        var first = F(TestPaths.W(@"C:\a\DSCF0001.JPG"));
        var jpg = F(TestPaths.W(@"C:\b\DSCF0001.JPG")); var raf = F(TestPaths.W(@"C:\b\DSCF0001.RAF"));
        var other = F(TestPaths.W(@"Z:\out\_Kusurlu\2026-01\DSCF0001.RAF")); // _Kusurlu'da aynı adlı RAW var: eş birlikte yeni ad alır
        var p = Planner.Build(new[] { first, jpg, raf, other }, new List<DuplicateGroup>(), new PlanOptions { DestinationRoot = TestPaths.W(@"Z:\out") },
            flawed: new HashSet<MediaFile> { jpg, raf });
        Assert.Equal(PlanAction.Flawed, Of(p, raf).Action);
        Assert.Equal(TestPaths.W(@"Z:\out\_Kusurlu\2026-01"), Of(p, raf).TargetDir);
        Assert.Equal("2026-01-03 DSCF0001.JPG", Of(p, jpg).TargetName);
        Assert.Equal("2026-01-03 DSCF0001.RAF", Of(p, raf).TargetName);
    }
}
