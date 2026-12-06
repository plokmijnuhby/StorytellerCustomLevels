using HarmonyLib;

namespace CustomLevels.hooks;

[HarmonyPatch(typeof(Platform), nameof(Platform.GetPathForSaveSlot))]
internal class Platform_GetPathForSaveSlot
{
    static bool Prefix(int slot, ref string __result)
    {
        __result = $"./custom_levels/save_{slot}";
        return false;
    }
}
