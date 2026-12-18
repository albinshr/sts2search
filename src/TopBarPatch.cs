using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace SearchCards;

[HarmonyPatch(typeof(NTopBar), "Initialize")]
internal static class TopBarPatch
{
    private static void Postfix(NTopBar __instance, IRunState runState)
    {
        try
        {
            SearchButton.RunState = runState;
            SearchButton.AddTo(__instance);
        }
        catch (Exception ex)
        {
            Log.Error("[Search] NTopBar.Initialize patch failed: " + ex.Message);
        }
    }
}
