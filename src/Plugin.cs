using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using System.Reflection;

namespace CustomLevels;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    public static ManualLogSource logger;
    public static ConfigEntry<bool> event_logging;
    public static ConfigEntry<bool> anim_logging;

    public override void Load()
    {
        logger = Log;
        Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly());
        event_logging = Config.Bind(
            "Logging", "event_logging", false, "Log events during goal evaluation"
        );
        anim_logging = Config.Bind(
            "Logging", "anim_logging", false, "Log animations"
        );
    }
}
