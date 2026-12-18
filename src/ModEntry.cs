using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace SearchCards;

[ModInitializer("Initialize")]
public static class ModEntry
{
    private static readonly Type[] PatchClasses =
    {
        typeof(TopBarPatch),
        typeof(CardLibraryOpenedPatch),
        typeof(CardLibraryClosedPatch),
        typeof(CardVisibilityPatch),
        typeof(UpdateFilterPatch),
        typeof(SearchOrderingPatch),
        typeof(UpdateCardPoolFilterPatch),
        typeof(ShowCardDetailPatch)
    };

    public static void Initialize()
    {
        Harmony harmony = new Harmony("searchcards");
        int applied = 0;
        foreach (Type patchClass in PatchClasses)
        {
            try
            {
                harmony.CreateClassProcessor(patchClass).Patch();
                applied++;
            }
            catch (Exception ex)
            {
                Log.Error($"[Search] patch {patchClass.Name} failed: {ex.Message}");
            }
        }
        Log.Info($"[Search] loaded: {applied}/{PatchClasses.Length} patches applied");
    }
}
