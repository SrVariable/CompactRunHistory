using CompactRunHistory.Data;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;

namespace CompactRunHistory.Tests.Data;

public class CompactRunTests
{
    // These tests only check ordering, so the per-player stats can stay empty.
    private static CompactPlayer FakePlayer(RunHistory history, RunHistoryPlayer player) =>
        new(player, 0, 0, 0, 0, 0, 0, []);

    private static MapPointHistoryEntry Point(MapPointType type, ModelId? modelId = null) => new()
    {
        MapPointType = type,
        Rooms = [new MapPointRoomHistoryEntry { RoomType = RoomType.Monster, ModelId = modelId }],
    };

    private static MapPointHistoryEntry PointWithoutRooms() => new() { MapPointType = MapPointType.Unknown };

    private static RunHistory History(params List<MapPointHistoryEntry>[] acts) => new()
    {
        Players = [new RunHistoryPlayer { Id = 1 }],
        MapPointHistory = [.. acts],
    };

    private static CompactRun FromHistory(RunHistory history, ulong localPlayerId = 1) =>
        CompactRun.FromHistory("run", history, localPlayerId, FakePlayer);

    [Fact]
    public void FromHistory_PutsLocalPlayerFirst()
    {
        var history = new RunHistory { Players = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }] };

        CompactRun run = FromHistory(history, localPlayerId: 2);

        Assert.Equal(new ulong[] { 2, 1, 3 }, run.Players.Select(p => p.Player.Id));
    }

    [Fact]
    public void FromHistory_UnknownLocalPlayer_KeepsSavedOrder()
    {
        var history = new RunHistory { Players = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }] };

        CompactRun run = FromHistory(history, localPlayerId: 99);

        Assert.Equal(new ulong[] { 1, 2, 3 }, run.Players.Select(p => p.Player.Id));
    }

    [Fact]
    public void FromHistory_PathSkipsPointsWithoutRooms()
    {
        RunHistory history = History([Point(MapPointType.Monster), PointWithoutRooms()]);

        CompactRun run = FromHistory(history);

        Assert.Equal(MapPointType.Monster, Assert.Single(run.Path).Point);
    }

    [Fact]
    public void FromHistory_FloorCountsEveryPointInEveryAct()
    {
        RunHistory history = History(
            [Point(MapPointType.Monster), PointWithoutRooms()],
            [Point(MapPointType.Elite)]);

        CompactRun run = FromHistory(history);

        Assert.Equal(3, run.Floor);
    }

    [Fact]
    public void FromHistory_OnlyBossAndAncientKeepTheirModelId()
    {
        var boss = new ModelId("ENCOUNTER", "BOSS");
        var ancient = new ModelId("EVENT", "ANCIENT");
        RunHistory history = History([
            Point(MapPointType.Monster, new ModelId("ENCOUNTER", "MONSTER")),
            Point(MapPointType.Boss, boss),
            Point(MapPointType.Ancient, ancient),
        ]);

        CompactRun run = FromHistory(history);

        Assert.Equal(new ModelId?[] { null, boss, ancient }, run.Path.Select(r => r.ModelId));
    }
}
