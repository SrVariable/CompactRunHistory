using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;

namespace CompactRunHistory.Data;

public readonly record struct CompactRoom(MapPointType Point, RoomType Room, ModelId? ModelId);

public sealed record CompactPlayer(
    RunHistoryPlayer Player,
    int Hp,
    int MaxHp,
    int? Gold,
    int RelicCount,
    int CardCount,
    int PotionSlotCount,
    IReadOnlyList<PotionModel> Potions)
{
    public static CompactPlayer FromHistory(RunHistory history, RunHistoryPlayer player)
    {
        CharacterModel character = SaveUtil.CharacterOrDeprecated(player.Character);
        return FromHistory(history, player, character.StartingHp, character.StartingGold);
    }

    // Tests pass the starting values because resolving the character needs the game's model database.
    internal static CompactPlayer FromHistory(RunHistory history, RunHistoryPlayer player, int startingHp, int startingGold)
    {
        var (hp, maxHp, gold) = (startingHp, startingHp, startingGold);
        if (history.MapPointHistory.LastOrDefault()?.LastOrDefault() is { } lastPoint)
        {
            PlayerMapPointHistoryEntry stats = lastPoint.GetEntry(player.Id);
            (hp, maxHp, gold) = (stats.CurrentHp, stats.MaxHp, stats.CurrentGold);
        }

        List<PotionModel> potions = player.Potions
            .Select(PotionModel.FromSerializable)
            .Take(player.MaxPotionSlotCount)
            .ToList();

        return new CompactPlayer(
            Player: player,
            Hp: hp,
            MaxHp: maxHp,
            Gold: history.GameMode == GameMode.Blitz ? null : gold,
            RelicCount: player.Relics.Count(),
            CardCount: player.Deck.Count(),
            PotionSlotCount: player.MaxPotionSlotCount,
            Potions: potions);
    }
}

public sealed record CompactRun(
    string FileName,
    bool Win,
    RunHistory History,
    IReadOnlyList<CompactPlayer> Players,
    float RunTime,
    int Floor,
    IReadOnlyList<CompactRoom> Path,
    DateTime StartTime,
    string Seed,
    GameMode GameMode,
    string BuildId)
{
    public bool IsMultiplayer => Players.Count > 1;

    public static CompactRun FromHistory(string fileName, RunHistory history) =>
        FromHistory(fileName, history, PlatformUtil.GetLocalPlayerId(history.PlatformType), CompactPlayer.FromHistory);

    // Tests pass the local id and player factory because both need the running game (platform, model database).
    internal static CompactRun FromHistory(
        string fileName,
        RunHistory history,
        ulong localPlayerId,
        Func<RunHistory, RunHistoryPlayer, CompactPlayer> toPlayer)
    {
        RunHistoryPlayer local = history.Players.FirstOrDefault(p => p.Id == localPlayerId) ?? history.Players[0];
        List<CompactPlayer> players = history.Players
            .Where(p => p != local)
            .Prepend(local)
            .Select(p => toPlayer(history, p))
            .ToList();

        List<CompactRoom> path = history.MapPointHistory
            .SelectMany(act => act)
            .Where(point => point.Rooms.Count > 0)
            .Select(ToRoom)
            .ToList();

        return new CompactRun(
            FileName: fileName,
            Win: history.Win,
            History: history,
            Players: players,
            RunTime: history.RunTime,
            Floor: history.MapPointHistory.Sum(act => act.Count),
            Path: path,
            StartTime: DateTimeOffset.FromUnixTimeSeconds(history.StartTime).LocalDateTime,
            Seed: history.Seed,
            GameMode: history.GameMode,
            BuildId: history.BuildId);
    }

    private static CompactRoom ToRoom(MapPointHistoryEntry point)
    {
        MapPointRoomHistoryEntry room = point.Rooms[0];
        ModelId? modelId = point.MapPointType is MapPointType.Boss or MapPointType.Ancient ? room.ModelId : null;
        return new CompactRoom(point.MapPointType, room.RoomType, modelId);
    }
}
