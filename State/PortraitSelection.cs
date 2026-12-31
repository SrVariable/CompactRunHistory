namespace CompactRunHistory.State;

public sealed class PortraitSelection(IEnumerable<ulong> playerIds)
{
    private readonly List<ulong> _playerIds = playerIds.ToList();

    public int SelectedIndex { get; private set; }

    public ulong SelectedPlayerId => _playerIds[SelectedIndex];

    public bool Select(int index)
    {
        if (index == SelectedIndex)
        {
            return false;
        }
        SelectedIndex = index;
        return true;
    }

    public bool SelectPlayer(ulong playerId)
    {
        int index = _playerIds.IndexOf(playerId);
        return index >= 0 && Select(index);
    }

    public bool Reset() => Select(0);
}
