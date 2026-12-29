using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Potions;
using MegaCrit.Sts2.Core.Rooms;

namespace CompactRunHistory.UI;

public class NCompactRunHistoryEntry : PanelContainer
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

    private static readonly Color HpColor = new(1f, 0.392157f, 0.392157f);
    private static readonly Color FloorColor = new(0.772549f, 0.854902f, 0.807843f);
    private static readonly Color PanelColor = new(0.117647f, 0.168627f, 0.188235f, 0.501961f);
    private static readonly Color WinColor = StsColors.green;
    private static readonly Color LossColor = StsColors.red;
    private static readonly Color DreadModeColor = StsColors.aqua;
    private static readonly Color BlitzModeColor = StsColors.green;
    private static readonly Color StandardModeColor = StsColors.cream;
    private static readonly Color DailyModeColor = StsColors.blue;
    private static readonly Color MetaKeyColor = StsColors.gold;

    public static NCompactRunHistoryEntry Create()
    {
        var entry = new NCompactRunHistoryEntry();
        var style = new StyleBoxFlat
        {
            BgColor = PanelColor,
            BorderColor = Random.Shared.Next(2) == 0 ? WinColor : LossColor,
        };
        style.SetBorderWidthAll(3);
        style.SetCornerRadiusAll(10);
        style.SetContentMarginAll(18);
        entry.AddThemeStyleboxOverride("panel", style);

        var mainHbox = new HBoxContainer();
        mainHbox.AddThemeConstantOverride("separation", 24);
        entry.AddChild(mainHbox);

        Texture2D characterTex = ModelDb.Character<Defect>().IconTexture;
        mainHbox.AddChild(CreateIcon(characterTex, 96));

        var middle = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        middle.AddThemeConstantOverride("separation", 10);
        mainHbox.AddChild(middle);

        var stats = new HBoxContainer();
        stats.AddThemeConstantOverride("separation", 28);
        stats.AddChild(CreateStat(PreloadManager.Cache.GetTexture2D(HeartPath), "10/80", HpColor));
        stats.AddChild(CreateStat(PreloadManager.Cache.GetTexture2D(GoldPath), "69", StsColors.gold));
        stats.AddChild(CreateStat(PreloadManager.Cache.GetTexture2D(TimerPath), "09:30", StsColors.gold));
        stats.AddChild(CreateStat(PreloadManager.Cache.GetTexture2D(FloorPath), "3", FloorColor));
        middle.AddChild(stats);

        var counts = new HBoxContainer();
        counts.AddThemeConstantOverride("separation", 36);
        counts.AddChild(CreateLabel("Relics: 8", StsColors.gold));
        counts.AddChild(CreateLabel("Cards: 74", StsColors.gold));

        var potions = new HBoxContainer();
        potions.AddThemeConstantOverride("separation", 4);
        potions.AddChild(CreatePotionSlot(ModelDb.Potion<BloodPotion>().Image));
        potions.AddChild(CreatePotionSlot(ModelDb.Potion<BlockPotion>().Image));
        potions.AddChild(CreatePotionSlot(null));
        counts.AddChild(potions);
        middle.AddChild(counts);

        var path = new HBoxContainer();
        path.AddThemeConstantOverride("separation", 2);
        foreach (var room in FakePath())
        {
            path.AddChild(room);
        }
        middle.AddChild(NDragScrollStrip.Create(path, RoomIconSize));

        var meta = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        meta.AddThemeConstantOverride("separation", 2);
        meta.AddChild(CreateMetaLine("December 28, 2026,", StsColors.gold, "2:16 AM", StsColors.blue));
        meta.AddChild(CreateMetaLine("Seed:", MetaKeyColor, "UBBCKASJLWQE", StsColors.cream));
        meta.AddChild(CreateMetaLine("Singleplayer:", MetaKeyColor, "Dread", DreadModeColor));
        meta.AddChild(CreateMetaLabel("v0.115.0", MetaOpacity));
        mainHbox.AddChild(meta);

        return entry;
    }

    private static HBoxContainer CreateStat(Texture2D? icon, string text, Color? color = null)
    {
        var pair = new HBoxContainer();
        pair.AddThemeConstantOverride("separation", 8);
        if (icon != null)
        {
            pair.AddChild(CreateIcon(icon, 26));
        }
        pair.AddChild(CreateLabel(text, color));
        return pair;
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

    private static TextureRect? CreateRoomIcon(MapPointType point, RoomType room, ModelId? modelId = null)
    {
        var iconPath = ImageHelper.GetRoomIconPath(point, room, modelId);
        return iconPath == null ? null : CreateIcon(PreloadManager.Cache.GetCompressedTexture2D(iconPath), RoomIconSize);
    }

    private static IEnumerable<TextureRect> FakePath()
    {
        (MapPointType, RoomType)[] act =
        [
            (MapPointType.Monster, RoomType.Monster), (MapPointType.Unknown, RoomType.Event),
            (MapPointType.Monster, RoomType.Monster), (MapPointType.Shop, RoomType.Shop),
            (MapPointType.Elite, RoomType.Elite), (MapPointType.Unknown, RoomType.Event),
            (MapPointType.Treasure, RoomType.Treasure), (MapPointType.RestSite, RoomType.RestSite),
            (MapPointType.Monster, RoomType.Monster), (MapPointType.Elite, RoomType.Elite),
            (MapPointType.Unknown, RoomType.Event), (MapPointType.Elite, RoomType.Elite),
            (MapPointType.Unknown, RoomType.Event), (MapPointType.Unknown, RoomType.Event),
            (MapPointType.Unknown, RoomType.Event), (MapPointType.Unknown, RoomType.Event),
            (MapPointType.Unknown, RoomType.Event), (MapPointType.Unknown, RoomType.Event),
            (MapPointType.RestSite, RoomType.RestSite),
        ];
        var ancient = ModelDb.AllAncients.First().Id;
        var boss = ModelDb.AllEncounters.First(e => e.RoomType == RoomType.Boss).Id;

        for (var i = 0; i < 2; i++)
        {
            var icons = act.Select(r => CreateRoomIcon(r.Item1, r.Item2))
                .Prepend(CreateRoomIcon(MapPointType.Ancient, RoomType.Event, ancient))
                .Append(CreateRoomIcon(MapPointType.Boss, RoomType.Boss, boss));
            foreach (var icon in icons.OfType<TextureRect>())
            {
                yield return icon;
            }
        }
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

    // Two labels instead of one RichTextLabel: a Label sizes itself to its text, which keeps the
    // right-aligned column simple.
    private static HBoxContainer CreateMetaLine(string key, Color keyColor, string value, Color valueColor)
    {
        var line = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        line.AddThemeConstantOverride("separation", 6);
        line.AddChild(CreateLabel(key, keyColor, MetaFontSize));
        line.AddChild(CreateLabel(value, valueColor, MetaFontSize));
        return line;
    }

    private static Label CreateMetaLabel(string text, float opacity)
    {
        var label = CreateLabel(text, StsColors.cream, MetaFontSize);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.Modulate = new Color(1, 1, 1, opacity);
        return label;
    }
}
