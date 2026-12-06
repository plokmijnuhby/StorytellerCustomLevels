using HarmonyLib;
using Steamworks;
using System;

namespace CustomLevels.hooks;

[HarmonyPatch(typeof(SteamUtils), nameof(SteamUtils.GetIPCountry))]
internal class SteamUtils_GetIPCountry
{
    static bool Prefix(ref string __result)
    {
        // If steam isn't running, default to United States, which is as good a default as any
        if (CSteamAPIContext.m_pSteamUtils == IntPtr.Zero)
        {
            __result = "US";
            return false;
        }
        return true;
    }
}