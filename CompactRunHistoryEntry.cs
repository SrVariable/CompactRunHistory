using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace CompactRunHistory;

[ModInitializer(nameof(Initialize))]
public static class CompactRunHistoryEntry
{
    private const string ModAuthor = "SrVariable";
    public const string ModId = "CompactRunHistory";
    private const string HarmonyId = $"{ModAuthor}.{ModId}";
    private static Harmony? _harmony;

    public static void Initialize()
    {
        try
        {
            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(CompactRunHistoryEntry).Assembly);
        }
        catch (Exception e)
        {
            Log.Error($"[{ModId}]: Failed to initialize {e}");
        }
    }
}
