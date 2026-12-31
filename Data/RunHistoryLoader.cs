using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;

namespace CompactRunHistory.Data;

public class RunHistoryLoader
{
    private readonly List<string> _names;
    private readonly Func<string, CompactRun?> _load;
    private int _nextIndex;

    public RunHistoryLoader() : this(ModHelper.GetRunHistoryNames(), TryLoad)
    {
    }

    // Tests pass their own names and loader because ModHelper needs the running game.
    internal RunHistoryLoader(IEnumerable<string> oldestFirstNames, Func<string, CompactRun?> load)
    {
        _names = oldestFirstNames.Reverse().ToList();
        _load = load;
    }

    public bool HasMore => _nextIndex < _names.Count;

    public bool IsLoaded(string fileName)
    {
        int index = _names.IndexOf(fileName);
        return index >= 0 && index < _nextIndex;
    }

    public bool Contains(string fileName) => _names.Contains(fileName);

    public List<CompactRun> LoadNext(int count)
    {
        var runs = new List<CompactRun>();
        int end = Math.Min(_nextIndex + count, _names.Count);
        for (; _nextIndex < end; _nextIndex++)
        {
            if (_load(_names[_nextIndex]) is { } run)
            {
                runs.Add(run);
            }
        }
        return runs;
    }

    private static CompactRun? TryLoad(string fileName)
    {
        try
        {
            RunHistory? history = ModHelper.LoadRunHistory(fileName);
            if (history == null)
            {
                Log.Error($"[{CompactRunHistoryEntry.ModId}]: Could not load run {fileName}");
                return null;
            }
            return CompactRun.FromHistory(fileName, history);
        }
        catch (Exception e)
        {
            Log.Error($"[{CompactRunHistoryEntry.ModId}]: Exception while loading run {fileName}: {e}");
            return null;
        }
    }
}
