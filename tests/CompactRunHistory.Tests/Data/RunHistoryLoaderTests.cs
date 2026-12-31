using CompactRunHistory.Data;
using MegaCrit.Sts2.Core.Runs;

namespace CompactRunHistory.Tests.Data;

public class RunHistoryLoaderTests
{
    // Minimal run: the loader only cares about which file it came from.
    private static CompactRun FakeRun(string fileName) => new(
        FileName: fileName,
        Win: false,
        History: new RunHistory(),
        Players: [],
        RunTime: 0,
        Floor: 0,
        Path: [],
        StartTime: default,
        Seed: "",
        GameMode: GameMode.Standard,
        BuildId: "");

    [Fact]
    public void LoadNext_ReturnsNewestRunsFirst()
    {
        // Arrange
        var loader = new RunHistoryLoader(["old", "mid", "new"], FakeRun);

        // Act
        List<CompactRun> runs = loader.LoadNext(2);

        // Assert
        Assert.Equal(new[] { "new", "mid" }, runs.Select(r => r.FileName));
        Assert.True(loader.HasMore);
    }

    [Fact]
    public void LoadNext_SecondCall_ContinuesWhereItLeftOff()
    {
        var loader = new RunHistoryLoader(["old", "mid", "new"], FakeRun);

        loader.LoadNext(2);
        List<CompactRun> runs = loader.LoadNext(2);

        Assert.Equal(new[] { "old" }, runs.Select(r => r.FileName));
        Assert.False(loader.HasMore);
    }

    [Fact]
    public void LoadNext_FailedLoad_IsSkippedButCountsAsLoaded()
    {
        var loader = new RunHistoryLoader(["old", "broken", "new"], name => name == "broken" ? null : FakeRun(name));

        List<CompactRun> runs = loader.LoadNext(2);

        Assert.Equal(new[] { "new" }, runs.Select(r => r.FileName));
        // Otherwise the UI's "load until this run is loaded" loop never ends on a corrupt file.
        Assert.True(loader.IsLoaded("broken"));
    }

    [Fact]
    public void IsLoaded_IsFalseUntilTheRunIsReached()
    {
        var loader = new RunHistoryLoader(["old", "new"], FakeRun);

        Assert.False(loader.IsLoaded("new"));

        loader.LoadNext(1);

        Assert.True(loader.IsLoaded("new"));
        Assert.False(loader.IsLoaded("old"));
    }

    [Fact]
    public void Contains_UnknownName_ReturnsFalse()
    {
        var loader = new RunHistoryLoader(["old", "new"], FakeRun);

        Assert.True(loader.Contains("old"));
        Assert.False(loader.Contains("missing"));
        // Unknown names are never loaded, which is why the UI checks Contains first.
        Assert.False(loader.IsLoaded("missing"));
    }

    [Fact]
    public void LoadNext_EmptyHistory_ReturnsNothing()
    {
        var loader = new RunHistoryLoader([], FakeRun);

        Assert.False(loader.HasMore);
        Assert.Empty(loader.LoadNext(10));
    }
}
