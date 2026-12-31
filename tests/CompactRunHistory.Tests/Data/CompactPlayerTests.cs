using CompactRunHistory.Data;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace CompactRunHistory.Tests.Data;

public class CompactPlayerTests
{
    private const int StartingHp = 80;
    private const int StartingGold = 99;

    private static readonly RunHistoryPlayer Player = new() { Id = 1 };

    private static MapPointHistoryEntry Point(int hp, int maxHp, int gold) => new()
    {
        MapPointType = MapPointType.Monster,
        PlayerStats = [new PlayerMapPointHistoryEntry { PlayerId = Player.Id, CurrentHp = hp, MaxHp = maxHp, CurrentGold = gold }],
    };

    private static CompactPlayer FromHistory(RunHistory history) =>
        CompactPlayer.FromHistory(history, Player, StartingHp, StartingGold);

    [Fact]
    public void FromHistory_UsesStatsFromTheLastMapPoint()
    {
        var history = new RunHistory
        {
            MapPointHistory = [[Point(70, 80, 120)], [Point(30, 75, 200), Point(45, 75, 250)]],
        };

        CompactPlayer player = FromHistory(history);

        Assert.Equal(45, player.Hp);
        Assert.Equal(75, player.MaxHp);
        Assert.Equal(250, player.Gold);
    }

    [Fact]
    public void FromHistory_NoMapHistory_UsesStartingValues()
    {
        CompactPlayer player = FromHistory(new RunHistory());

        Assert.Equal(StartingHp, player.Hp);
        Assert.Equal(StartingHp, player.MaxHp);
        Assert.Equal(StartingGold, player.Gold);
    }

    [Fact]
    public void FromHistory_Blitz_HidesGold()
    {
        var history = new RunHistory { GameMode = GameMode.Blitz, MapPointHistory = [[Point(45, 75, 250)]] };

        CompactPlayer player = FromHistory(history);

        Assert.Null(player.Gold);
    }
}
