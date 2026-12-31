using CompactRunHistory.Data;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;

namespace CompactRunHistory.UI;

public class NCompactRunHistory : NSubmenu
{
    private const int RowWidth = 1200;
    private const int BatchSize = 20;
    private const float LoadMoreMargin = 600f;

    private static readonly AccessTools.FieldRef<NRunHistory, List<string>> RunNames =
        AccessTools.FieldRefAccess<NRunHistory, List<string>>("_runNames");

    private static readonly Func<NRunHistory, int, Task> RefreshAndSelectRun =
        AccessTools.MethodDelegate<Func<NRunHistory, int, Task>>(
            AccessTools.Method(typeof(NRunHistory), "RefreshAndSelectRun"));

    private static readonly AccessTools.FieldRef<NRunHistory, int> RunIndex =
        AccessTools.FieldRefAccess<NRunHistory, int>("_index");

    private static readonly Action<NRunHistory, NRunHistoryPlayerIcon> SelectPlayer =
        AccessTools.MethodDelegate<Action<NRunHistory, NRunHistoryPlayerIcon>>(
            AccessTools.Method(typeof(NRunHistory), "SelectPlayer"));

    private static readonly AccessTools.FieldRef<NRunHistory, NRunHistoryPlayerIcon?> SelectedPlayerIcon =
        AccessTools.FieldRefAccess<NRunHistory, NRunHistoryPlayerIcon?>("_selectedPlayerIcon");

    private static readonly AccessTools.FieldRef<NScrollableContainer, float> TargetScrollY =
        AccessTools.FieldRefAccess<NScrollableContainer, float>("_targetDragPosY");

    private NScrollableContainer _screenContents = null!;
    private VBoxContainer _list = null!;
    private readonly RunHistoryLoader _loader = new();
    private int _runsLeftInBatch;

    private NRunHistory? _openedRunHistory;

    protected override Control? InitialFocusedControl => null;

    public static NCompactRunHistory Create()
    {
        var screen = new NCompactRunHistory();
        screen.SetAnchorsPreset(LayoutPreset.FullRect);

        var mask = new Control
        {
            Name = "Mask",
            ClipContents = true,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        mask.SetAnchorsPreset(LayoutPreset.FullRect);

        var list = new VBoxContainer
        {
            Name = "Content",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        list.AddThemeConstantOverride("separation", 20);
        list.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        mask.AddChild(list);

        var runHistory = NRunHistory.Create()!;

        var screenContents = runHistory.GetNode<NScrollableContainer>("ScreenContents");
        screenContents.GetNode("Content").Free();
        screenContents.AddChild(mask);
        screenContents.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        screenContents.OffsetTop = 80;
        screenContents.OffsetBottom = -140;
        runHistory.RemoveChild(screenContents);
        screen.AddChild(screenContents);
        screenContents.DisableScrollingIfContentFits();
        screen._screenContents = screenContents;
        screen._list = list;

        var backButton = runHistory.GetNode<NBackButton>("BackButton");
        runHistory.RemoveChild(backButton);
        screen.AddChild(backButton);

        runHistory.Free();

        screen.LoadNextBatch();
        list.Connect(Control.SignalName.ItemRectChanged, Callable.From(screen.LoadMoreIfNearEnd));
        return screen;
    }

    private void LoadNextBatch() => AddRows(_loader.LoadNext(BatchSize));

    private void AddRows(List<CompactRun> runs)
    {
        foreach (CompactRun run in runs)
        {
            var entry = NCompactRunHistoryEntry.Create(run, RowWidth);
            entry.Clicked += OpenRun;
            entry.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            _list.AddChild(entry);
        }
    }

    private void LoadMoreIfNearEnd()
    {
        float viewportHeight = _list.GetParent<Control>().Size.Y;
        // NOTE(srvariable): Before the first layout every size is 0, which would look like the end of the list.
        if (_runsLeftInBatch > 0 || !_loader.HasMore || viewportHeight <= 0f)
        {
            return;
        }
        float viewBottom = -_list.Position.Y + viewportHeight;
        if (viewBottom >= _list.Size.Y - LoadMoreMargin)
        {
            _runsLeftInBatch = BatchSize;
            GetTree().ProcessFrame += LoadBatchStep;
        }
    }

    // NOTE(srvariable): One run per frame, because loading a whole batch in a single frame makes the scroll stutter.
    private void LoadBatchStep()
    {
        AddRows(_loader.LoadNext(1));
        _runsLeftInBatch--;
        if (_runsLeftInBatch > 0 && _loader.HasMore)
        {
            return;
        }
        _runsLeftInBatch = 0;
        GetTree().ProcessFrame -= LoadBatchStep;
        // NOTE(srvariable): In case the user kept scrolling while the batch was loading.
        LoadMoreIfNearEnd();
    }

    public override void _Ready()
    {
        ConnectSignals();
        // NOTE(srvariable): The container's _Ready hides the scrollbar right after sizing it, and our rows are
        // already laid out by then, so force it to re-check whether it is needed.
        _screenContents.UpdatePadding();
    }

    private void OpenRun(NCompactRunHistoryEntry entry)
    {
        var runHistory = _stack.PushSubmenuType<NRunHistory>();
        _openedRunHistory = runHistory;
        int index = RunNames(runHistory).IndexOf(entry.FileName);
        if (index < 0)
        {
            Log.Error($"[{CompactRunHistoryEntry.ModId}]: Run {entry.FileName} is not in the game's run history");
            return;
        }
        if (index > 0)
        {
            TaskHelper.RunSafely(RefreshAndSelectRun(runHistory, index));
        }
        ShowPlayerIn(runHistory, entry.SelectedPlayerId);
    }

    // NOTE(srvariable): Must run after RefreshAndSelectRun, because it loads synchronously and selects the local player, otherwise it would undo this.
    private static void ShowPlayerIn(NRunHistory runHistory, ulong playerId)
    {
        // NOTE(srvariable): Skips icons queued for deletion, because DisplayRun only queues the previous run's icons and a co-op partner has the same id in both runs.
        NRunHistoryPlayerIcon? icon = runHistory.GetNode("%PlayerIconContainer").GetChildren()
            .OfType<NRunHistoryPlayerIcon>()
            .FirstOrDefault(i => !i.IsQueuedForDeletion() && i.Player.Id == playerId);
        if (icon != null && icon != SelectedPlayerIcon(runHistory))
        {
            SelectPlayer(runHistory, icon);
        }
    }

    protected override void OnSubmenuShown()
    {
        if (_openedRunHistory is not { } runHistory)
        {
            return;
        }
        _openedRunHistory = null;

        string? fileName = RunNames(runHistory).ElementAtOrDefault(RunIndex(runHistory));
        if (fileName == null || !_loader.Contains(fileName))
        {
            return;
        }

        bool loadedMore = false;
        while (!_loader.IsLoaded(fileName))
        {
            LoadNextBatch();
            loadedMore = true;
        }

        NCompactRunHistoryEntry? entry = _list.GetChildren()
            .OfType<NCompactRunHistoryEntry>()
            .FirstOrDefault(e => e.FileName == fileName);
        if (entry == null)
        {
            return;
        }
        if (SelectedPlayerIcon(runHistory) is { } selectedIcon)
        {
            entry.SelectPlayer(selectedIcon.Player.Id);
        }
        if (loadedMore)
        {
            Callable.From(() => ScrollIntoView(entry)).CallDeferred();
        }
        else
        {
            ScrollIntoView(entry);
        }
    }

    public override void OnSubmenuClosed()
    {
        base.OnSubmenuClosed();
        _screenContents.InstantlyScrollToTop();
        foreach (NCompactRunHistoryEntry entry in _list.GetChildren().OfType<NCompactRunHistoryEntry>())
        {
            entry.ResetPlayer();
        }
    }

    private void ScrollIntoView(Control row)
    {
        float viewportHeight = _list.GetParent<Control>().Size.Y;
        float limit = Mathf.Min(viewportHeight - _list.Size.Y, 0f);
        float rowTop = row.Position.Y;
        float rowBottom = rowTop + row.Size.Y;

        ref float offset = ref TargetScrollY(_screenContents);
        if (rowTop + offset < 0f)
        {
            offset = -rowTop;
        }
        else if (rowBottom + offset > viewportHeight)
        {
            offset = viewportHeight - rowBottom;
        }
        offset = Mathf.Clamp(offset, limit, 0f);
    }
}
