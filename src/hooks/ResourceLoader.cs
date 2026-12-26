using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace CustomLevels.hooks;

[HarmonyPatch(typeof(ResourceLoader), nameof(ResourceLoader.HasAnimation))]
internal class ResourceLoader_HasAnimation
{
    static void Postfix(string id, ref bool __result)
    {
        __result = __result
            || AnimationUtils.cache.ContainsKey(id)
            || (Storyteller.game.IsCurrentPageALevel()
                && AnimationUtils.chapterCache[Storyteller.game.pageChapter.chapterId].ContainsKey(id));
        if (Plugin.anim_logging.Value)
        {
            if (__result)
            {
                Plugin.logger.LogMessage("Fetching asset for " + id);
            }
            else
            {
                Plugin.logger.LogMessage("No asset available for " + id);
            }
        }
    }
}


[HarmonyPatch(typeof(ResourceLoader), nameof(ResourceLoader.GetAnimation))]
internal class ResourceLoader_GetAnimation
{
    static bool Prefix(string id, ref Il2CppReferenceArray<FrameSpec> __result)
    {
        return !(AnimationUtils.cache.TryGetValue(id, out __result)
            || (Storyteller.game.IsCurrentPageALevel()
                && AnimationUtils.chapterCache[Storyteller.game.pageChapter.chapterId].TryGetValue(id, out __result)));
    }
}
