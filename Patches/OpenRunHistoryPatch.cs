using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Logging;
using CompactRunHistory.UI;

namespace CompactRunHistory.Patches;

[HarmonyPatch(typeof(NCompendiumSubmenu), "OpenRunHistory")]
internal static class NCompendiumSubmenuOpenRunHistoryPatch
{
    private static bool Prefix(NSubmenuStack ____stack)
    {
        var screen = ____stack.GetChildren().OfType<NCompactRunHistory>().FirstOrDefault();
        if (screen == null)
        {
            screen = NCompactRunHistory.Create();
            screen.Visible = false;
            ____stack.AddChildSafely(screen);
        }
        ____stack.Push(screen);
        Log.Info($"[{CompactRunHistoryEntry.ModId}]: Opening compact run history");

        return false;
    }
}
