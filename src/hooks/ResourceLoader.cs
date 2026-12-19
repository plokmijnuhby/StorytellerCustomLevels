using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CustomLevels.hooks;
/*
[HarmonyPatch(typeof(ResourceLoader), nameof(ResourceLoader.GetSprite))]
internal class ResourceLoader_GetSprite
{
    static bool Prefix(ref string id, ref Sprite __result)
    {
        if (id != "illustration_custom")
        {
            return true;
        }

        byte[] data;
        string folder = "./custom_levels";
        try
        {
            data = File.ReadAllBytes(folder + "/illustration.png");
        }
        // If there is no illustration, load the blank illustration "illustration_marco" instead.
        catch (IOException)
        {
            id = "illustration_marco";
            return true;
        }
        // Exact dimensions should be 818x1228, but these will be overwritten.
        Texture2D tex = new(0, 0);
        tex.LoadImage(data, true);
        // The 614 here (=1228*0.5) determines how much the image is scaled up or down.
        __result = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 614);
        return false;
    }
}
*/

[HarmonyPatch(typeof(ResourceLoader), nameof(ResourceLoader.HasAnimation))]
internal class ResourceLoader_HasAnimation
{
    static void Postfix(string id, ref bool __result)
    {
        __result = __result || AnimationUtils.cache.ContainsKey(id);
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
        return !AnimationUtils.cache.TryGetValue(id, out __result);
    }
}
