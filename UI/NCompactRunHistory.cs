using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;

namespace CompactRunHistory.UI;

public class NCompactRunHistory : NSubmenu
{
    private const int RowWidth = 1200;

    private NScrollableContainer _screenContents = null!;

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

        var backButton = runHistory.GetNode<NBackButton>("BackButton");
        runHistory.RemoveChild(backButton);
        screen.AddChild(backButton);

        runHistory.Free();

        for (var i = 0; i < 8; i++)
        {
            var entry = NCompactRunHistoryEntry.Create();
            entry.CustomMinimumSize = new Vector2(RowWidth, 0);
            entry.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            list.AddChild(entry);
        }
        return screen;
    }

    public override void _Ready()
    {
        ConnectSignals();
        // The container's _Ready hides the scrollbar right after sizing it, and our rows are
        // already laid out by then, so force it to re-check whether it is needed.
        _screenContents.UpdatePadding();
    }
}
