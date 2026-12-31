using CompactRunHistory.State;

namespace CompactRunHistory.Tests.State;

public class PortraitSelectionTests
{
    private static PortraitSelection Selection() => new([10, 20, 30]);

    [Fact]
    public void SelectedIndex_StartsAtLocalPlayer()
    {
        PortraitSelection selection = Selection();

        Assert.Equal(0, selection.SelectedIndex);
        Assert.Equal(10UL, selection.SelectedPlayerId);
    }

    [Fact]
    public void Select_OtherPortrait_MovesTheSelection()
    {
        PortraitSelection selection = Selection();

        Assert.True(selection.Select(1));
        Assert.Equal(20UL, selection.SelectedPlayerId);

        Assert.True(selection.Select(2));
        Assert.Equal(30UL, selection.SelectedPlayerId);
    }

    [Fact]
    public void Select_SelectedPortrait_ReportsNoChange()
    {
        PortraitSelection selection = Selection();
        selection.Select(1);

        Assert.False(selection.Select(1));
        Assert.Equal(1, selection.SelectedIndex);
    }

    [Fact]
    public void SelectPlayer_KnownId_SelectsTheirPortrait()
    {
        PortraitSelection selection = Selection();

        Assert.True(selection.SelectPlayer(30));
        Assert.Equal(2, selection.SelectedIndex);
    }

    [Fact]
    public void SelectPlayer_IdWithoutPortrait_KeepsTheSelection()
    {
        PortraitSelection selection = Selection();
        selection.Select(1);

        Assert.False(selection.SelectPlayer(99));
        Assert.Equal(1, selection.SelectedIndex);
    }

    [Fact]
    public void Reset_ReturnsToLocalPlayer()
    {
        PortraitSelection selection = Selection();
        selection.Select(2);

        Assert.True(selection.Reset());
        Assert.Equal(0, selection.SelectedIndex);
        Assert.False(selection.Reset());
    }
}
