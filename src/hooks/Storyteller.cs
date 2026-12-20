using HarmonyLib;

namespace CustomLevels.hooks;

[HarmonyPatch(typeof(Storyteller), nameof(Storyteller.LoadSlotAsCurrent))]
internal class Storyteller_LoadSlotAsCurrent
{
    static void Postfix()
    {
        var savegame = Storyteller.game.savegame;
        // Prevent displaying certain tutorial text
        savegame.seenStamps = true;
        // Prevent a check which crashes if there are too few levels in the game
        savegame.indexUnlocked = true;
        // Fix devil status
        savegame.isDevilFree &= Storyteller.game.savegameCache.totalDevilLevels != 0;
        // Just unlock the epilogue for player convenience
        savegame.seenEpilogue = true;
    }
}

[HarmonyPatch(typeof(Storyteller), nameof(Storyteller.GoToPage))]
class Storyteller_GoToPage
{
    static bool Prefix(Storyteller __instance, int pageIndex)
    {
        if (__instance.currentPage.pageType != PageType.Level)
        {
            Campaign.LoadCampaign();
            __instance.pages.Clear();
            __instance.LoadBookPages();
            __instance.SaveCurrentSlot();
        }

        if (__instance.savegameCache.totalDevilLevels != 0)
        {
            return true;
        }
        __instance.savegame.isDevilFree = false;
        var target = __instance.pages[pageIndex].type;
        if (target == PageType.Empty || target == PageType.Devil)
        {
            __instance.StartCredits();
            return false;
        }

        if (target == PageType.Chapter)
        {

        }

        return true;
    }
}
