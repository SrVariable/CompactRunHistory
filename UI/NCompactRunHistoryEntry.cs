using System.Globalization;
using CompactRunHistory.Data;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Runs;

namespace CompactRunHistory.UI;

public class NCompactRunHistoryEntry : NButton
{
    private const string HeartPath = "res://images/atlases/ui_atlas.sprites/top_bar/top_bar_heart.tres";
    private const string GoldPath = "res://images/atlases/ui_atlas.sprites/top_bar/top_bar_gold.tres";
    private const string TimerPath = "res://images/atlases/ui_atlas.sprites/top_bar/timer_icon.tres";
    private const string FloorPath = "res://images/atlases/ui_atlas.sprites/top_bar/top_bar_floor.tres";
    private const string PotionSlotPath = "res://images/packed/potions/potion_placeholder.png";

    private const int FontSize = 22;
    private const int MetaFontSize = 17;
    private const int RoomIconSize = 32;
    private const int PotionSize = 30;

    private const float MetaOpacity = 0.7f;
    private const double HoverFadeSeconds = 0.1;

    // NOTE(srvariable): The longest value each stat is sized for, so the columns line up across rows.
    private const string HpSample = "000/000";
    private const string GoldSample = "0000";
    private const float TimeSampleSeconds = 100 * 3600 - 1;
    private const string FloorSample = "00";

    private static readonly Color HpColor = new(1f, 0.392157f, 0.392157f);
    private static readonly Color FloorColor = new(0.772549f, 0.854902f, 0.807843f);
    private static readonly Color PanelColor = new(0.117647f, 0.168627f, 0.188235f, 0.501961f);
    private static readonly Color HoverPanelColor = PanelColor.Lightened(0.15f);
    private static readonly Color WinColor = StsColors.green;
    private static readonly Color LossColor = StsColors.red;

    private static readonly LocString DateFormat = new("run_history", "INFO.DATE_FORMAT");
    private static readonly LocString TimeFormat = new("run_history", "INFO.TIME_FORMAT");

    private PanelContainer _panel = null!;
    private StyleBoxFlat _style = null!;
    private Tween? _hoverTween;

    public string FileName { get; private set; } = "";

    public event Action<NCompactRunHistoryEntry>? Clicked;

    protected override string? ClickedSfx => null;
    protected override string? HoveredSfx => null;

    public static NCompactRunHistoryEntry Create(CompactRun run, float width)
    {
        var entry = new NCompactRunHistoryEntry
        {
            FileName = run.FileName,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            MouseFilter = MouseFilterEnum.Pass,
            _ignoreDragThreshold = NDragScrollStrip.DragThreshold,
        };

        entry._style = new StyleBoxFlat
        {
            BgColor = PanelColor,
            BorderColor = run.Win ? WinColor : LossColor,
        };
        entry._style.SetBorderWidthAll(3);
        entry._style.SetCornerRadiusAll(10);
        entry._style.SetContentMarginAll(18);

        entry._panel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(width, 0),
            MouseFilter = MouseFilterEnum.Pass,
        };
        entry._panel.SetAnchorsPreset(LayoutPreset.FullRect);
        entry._panel.AddThemeStyleboxOverride("panel", entry._style);
        entry._panel.Connect(Control.SignalName.MinimumSizeChanged, Callable.From(entry.FitPanel));
        entry.AddChild(entry._panel);

        var mainHbox = new HBoxContainer();
        mainHbox.AddThemeConstantOverride("separation", 24);
        entry._panel.AddChild(mainHbox);

        mainHbox.AddChild(CreateIcon(run.Character.IconTexture, 96));

        var middle = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        middle.AddThemeConstantOverride("separation", 10);
        mainHbox.AddChild(middle);

        var stats = new HBoxContainer();
        stats.AddThemeConstantOverride("separation", 28);
        stats.AddChild(CreateStat(HeartPath, $"{run.Hp}/{run.MaxHp}", HpSample, HpColor));
        if (run.Gold is { } gold)
        {
            stats.AddChild(CreateStat(GoldPath, $"{gold}", GoldSample, StsColors.gold));
        }
        string timeSample = TimeFormatting.Format(TimeSampleSeconds);
        stats.AddChild(CreateStat(TimerPath, TimeFormatting.Format(run.RunTime), timeSample, StsColors.gold));
        stats.AddChild(CreateStat(FloorPath, $"{run.Floor}", FloorSample, FloorColor));
        middle.AddChild(stats);

        var counts = new HBoxContainer();
        counts.AddThemeConstantOverride("separation", 36);
        counts.AddChild(CreateLabel(CountText("RELIC_HISTORY.header", "totalRelics", run.RelicCount), StsColors.gold));
        counts.AddChild(CreateLabel(CountText("DECK_HISTORY.header", "totalCards", run.CardCount), StsColors.gold));

        var potions = new HBoxContainer();
        potions.AddThemeConstantOverride("separation", 4);
        for (var i = 0; i < run.PotionSlotCount; i++)
        {
            potions.AddChild(CreatePotionSlot(i < run.Potions.Count ? run.Potions[i].Image : null));
        }
        counts.AddChild(potions);
        middle.AddChild(counts);

        var path = new HBoxContainer();
        path.AddThemeConstantOverride("separation", 2);
        foreach (CompactRoom room in run.Path)
        {
            if (CreateRoomIcon(room) is { } icon)
            {
                path.AddChild(icon);
            }
        }
        middle.AddChild(NDragScrollStrip.Create(path, RoomIconSize));

        DateTimeFormatInfo dateFormat = LocManager.Instance.CultureInfo.DateTimeFormat;
        var dateTime = new LocString("run_history", "INFO.DATE_TIME");
        dateTime.Add("Date", run.StartTime.ToString(DateFormat.GetRawText(), dateFormat));
        dateTime.Add("Time", run.StartTime.ToString(TimeFormat.GetRawText(), dateFormat));
        var seed = new LocString("run_history", "INFO.SEED");
        seed.Add("Seed", run.Seed);

        var meta = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        meta.AddThemeConstantOverride("separation", 2);
        meta.AddChild(CreateMetaRichLabel(dateTime.GetFormattedText()));
        meta.AddChild(CreateMetaRichLabel(seed.GetFormattedText()));
        meta.AddChild(CreateMetaRichLabel(GameModeText(run)));
        meta.AddChild(CreateMetaLabel(run.BuildId, MetaOpacity));
        mainHbox.AddChild(meta);

        return entry;
    }

    // NOTE(srvariable): ConnectSignals instead of base._Ready, because NButton's throws for subclasses.
    public override void _Ready()
    {
        ConnectSignals();
        FitPanel();
    }

    private void FitPanel() => CustomMinimumSize = _panel.GetCombinedMinimumSize();

    protected override void OnRelease() => Callable.From(() => Clicked?.Invoke(this)).CallDeferred();

    protected override void OnFocus()
    {
        base.OnFocus();
        FadeBackgroundTo(HoverPanelColor);
    }

    protected override void OnUnfocus() => FadeBackgroundTo(PanelColor);

    private void FadeBackgroundTo(Color color)
    {
        _hoverTween?.Kill();
        _hoverTween = CreateTween();
        _hoverTween.TweenProperty(_style, "bg_color", color, HoverFadeSeconds);
    }

    private static HBoxContainer CreateStat(string iconPath, string text, string sample, Color color)
    {
        var pair = new HBoxContainer();
        pair.AddThemeConstantOverride("separation", 8);
        pair.AddChild(CreateIcon(PreloadManager.Cache.GetTexture2D(iconPath), 26));
        Label label = CreateLabel(text, color);
        // NOTE(srvariable): On theme changed, because before entering the tree the label only has Godot's default font
        // and the width would be wrong.
        label.Connect(Control.SignalName.ThemeChanged, Callable.From(() => FitWidth(label, sample)));
        pair.AddChild(label);
        return pair;
    }

    // NOTE(srvariable): Every digit of the sample is swapped for the font's widest one, because digits don't all
    // have the same width.
    private static void FitWidth(Label label, string sample)
    {
        Font font = label.GetThemeFont("font");
        int fontSize = label.GetThemeFontSize("font_size");
        float Width(string text) => font.GetStringSize(text, HorizontalAlignment.Left, -1f, fontSize).X;

        char widest = "0123456789".MaxBy(digit => Width(digit.ToString()));
        string widestSample = new(sample.Select(c => char.IsAsciiDigit(c) ? widest : c).ToArray());
        label.CustomMinimumSize = new Vector2(Mathf.Ceil(Width(widestSample)), 0);
    }

    private static MarginContainer CreatePotionSlot(Texture2D? potion)
    {
        var slot = new MarginContainer();
        slot.AddChild(CreateIcon(PreloadManager.Cache.GetTexture2D(PotionSlotPath), PotionSize));
        if (potion != null)
        {
            slot.AddChild(CreateIcon(potion, PotionSize));
        }
        return slot;
    }

    private static MarginContainer? CreateRoomIcon(CompactRoom room)
    {
        string? iconPath = ImageHelper.GetRoomIconPath(room.Point, room.Room, room.ModelId);
        if (iconPath == null)
        {
            return null;
        }

        var stack = new MarginContainer();
        if (ImageHelper.GetRoomIconOutlinePath(room.Point, room.Room, room.ModelId) is { } outlinePath)
        {
            var outline = CreateIcon(PreloadManager.Cache.GetCompressedTexture2D(outlinePath), RoomIconSize);
            outline.Modulate = StsColors.quarterTransparentBlack;
            stack.AddChild(outline);
        }
        stack.AddChild(CreateIcon(PreloadManager.Cache.GetCompressedTexture2D(iconPath), RoomIconSize));
        return stack;
    }

    private static string CountText(string key, string variable, int count)
    {
        var text = new LocString("run_history", key);
        text.Add(variable, count);
        return text.GetFormattedText().TrimEnd(':', '：', ' ');
    }

    private static string GameModeText(CompactRun run)
    {
        var text = new LocString("run_history", "GAME_MODE.title");
        text.Add("PlayerCount", new LocString("run_history",
            run.IsMultiplayer ? "PLAYER_COUNT.multiplayer" : "PLAYER_COUNT.singleplayer"));
        text.Add("GameMode", new LocString("run_history", run.GameMode switch
        {
            GameMode.Standard => "GAME_MODE.standard",
            GameMode.Daily => "GAME_MODE.daily",
            GameMode.Dread => "GAME_MODE.dread",
            GameMode.Blitz => "GAME_MODE.blitz",
            _ => "GAME_MODE.unknown",
        }));
        return text.GetFormattedText();
    }

    private static TextureRect CreateIcon(Texture2D texture, int size) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
    };

    private static Label CreateLabel(string text, Color? color = null, int fontSize = FontSize)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        if (color is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }
        return label;
    }

    private static MegaRichTextLabel CreateMetaRichLabel(string bbcode)
    {
        var label = new MegaRichTextLabel
        {
            AutoSizeEnabled = false,
            BbcodeEnabled = true,
            Text = bbcode,
            FitContent = true,
            AutowrapMode = TextServer.AutowrapMode.Off,
            ScrollActive = false,
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ShrinkEnd,
        };
        // NOTE(srvariable): Its _Ready throws without a font override, so it gets the theme's own font
        // and the look doesn't change.
        label.AddThemeFontOverride(ThemeConstants.RichTextLabel.NormalFont, label.GetThemeFont(ThemeConstants.RichTextLabel.NormalFont));
        label.AddThemeFontSizeOverride("normal_font_size", MetaFontSize);
        label.AddThemeColorOverride("default_color", StsColors.cream);
        return label;
    }

    private static Label CreateMetaLabel(string text, float opacity)
    {
        var label = CreateLabel(text, StsColors.cream, MetaFontSize);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.Modulate = new Color(1, 1, 1, opacity);
        return label;
    }
}
