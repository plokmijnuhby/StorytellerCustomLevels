using HarmonyLib;
using System;
using UnityEngine;

namespace CustomLevels.hooks;

[HarmonyPatch(typeof(LevelPage), nameof(LevelPage.SimulateStory))]
internal class LevelPage_SimulateStory
{
    // This function, among other things, checks if the level is
    // one of the first two levels in the first chapter, and if so
    // does... something involving a cutscene I don't fully understand.
    // Anyway, the important thing is, if the first chapter has less than two
    // levels, this check crashes. The simplest fix is to just add a new chapter.
    // We also use this function to log events (if relevant).

    static string Stringify(string path, Il2CppSystem.Object o)
    {
        var type = o.GetIl2CppType();
        if (type.IsEnum || type.IsPrimitive)
        {
            bool isDefault = Il2CppSystem.Object.Equals(o, Il2CppSystem.Activator.CreateInstance(type));
            return isDefault ? "" : $" {path}={o.ToString()}";
        }
        string res = "";
        foreach (var field in type.GetFields())
        {
            string newPath = path == null ? field.Name : $"{path}.{field.Name}";
            if (!new string[] { "type", "frame", "source", "target" }.Contains(newPath))
            {
                res += Stringify(newPath, field.GetValue(o));
            }
        }
        return res;
    }
    static void Prefix()
    {
        var chapter = new Chapter()
        {
            id = "dummy"
        };
        chapter.levels.Add(new ChapterLevelEntry());
        chapter.levels.Add(new ChapterLevelEntry());
        Campaign.chapters.Insert(0, chapter);
    }
    static void Postfix(LevelPage __instance)
    {
        Campaign.chapters.RemoveAt(0);

        if (Plugin.event_logging.Value && __instance.state.previousStory.events.Length != 0)
        {
            var logger = Plugin.logger;
            logger.LogMessage("Logging events:");
            foreach (var storyEvent in __instance.state.story.events)
            {
                logger.LogMessage($"{storyEvent.type} {storyEvent.source} {storyEvent.target}"
                    + $"{Stringify(null, storyEvent)} (frame {storyEvent.frame})");
            }
        }
    }
}

[HarmonyPatch(typeof(LevelPage), nameof(LevelPage.ComputeLayout))]
internal class LevelPage_ComputeLayout
{
    static bool Prefix(LevelPage __instance, LevelSpec spec, ref LevelUILayout __result)
    {
        __result = new LevelUILayout();
        int frames = spec.frames;
        string settingIdSuffix;
        Transform mainAnchorSubgoals;
        Transform subgoalAnchor;
        int rows = (int)Math.Sqrt(frames);
        bool inSquare = frames == rows * rows;
        if (rows > 1 && rows % 2 == 1 && (frames - 1) / rows > rows)
        {
            rows++;
            inSquare = true;
        }
        int cols = (frames - 1) / rows + 1;
        switch (frames)
        {
            case < 4:
                settingIdSuffix = "wide3";
                __result.backgroundId = "background_ingame_wide3";
                __result.mainGoalAnchor = __instance.goalsAnchor3NoSubgoals;
                mainAnchorSubgoals = __instance.goalsAnchor3;
                subgoalAnchor = __instance.subgoalsAnchor3;
                __result.framesAnchor = __instance.framesAnchor3;
                __result.toolboxAnchor = __instance.toolsAnchor3;
                __result.framesContainerScale = 1.0f;
                rows = 1;
                break;
            case 7:
            case 8:
                settingIdSuffix = "wide3";
                __result.backgroundId = "background_ingame_wide8";
                __result.mainGoalAnchor = __instance.goalsAnchor8;
                mainAnchorSubgoals = __instance.goalsAnchor6;
                subgoalAnchor = __instance.subgoalsAnchor6;
                __result.framesAnchor = __instance.framesAnchor8;
                __result.toolboxAnchor = __instance.toolsAnchor8;
                __result.framesContainerScale = 0.78f;
                break;
            case int _ when inSquare:
                settingIdSuffix = "wide6";
                __result.backgroundId = "background_ingame_wide4";
                __result.mainGoalAnchor = __instance.goalsAnchor4NoSubgoals;
                mainAnchorSubgoals = __instance.goalsAnchor4;
                subgoalAnchor = __instance.subgoalsAnchor4;
                __result.framesAnchor = __instance.framesAnchor4;
                __result.toolboxAnchor = __instance.toolsAnchor4;
                __result.framesContainerScale = (0.64f / rows - 0.01f) / 0.31f * 0.95f;
                break;
            default:
                settingIdSuffix = "wide6";
                __result.backgroundId = "background_ingame_wide6";
                __result.mainGoalAnchor = __instance.goalsAnchor6NoSubgoals;
                mainAnchorSubgoals = __instance.goalsAnchor6;
                subgoalAnchor = __instance.subgoalsAnchor6;
                __result.framesAnchor = __instance.framesAnchor6;
                __result.toolboxAnchor = __instance.toolsAnchor6;
                __result.framesContainerScale = (0.64f / rows - 0.01f) / 0.31f;
                break;
        }

        if (spec.HasRegularSubgoals() || (spec.HasDevilSubgoals() && Storyteller.game.IsDevilUnlocked()))
        {
            __result.mainGoalAnchorPostSubgoalReveal = mainAnchorSubgoals;
            __result.subgoalAnchor = subgoalAnchor;
        }
        else
        {
            __result.mainGoalAnchorPostSubgoalReveal = __result.mainGoalAnchor;
        }
        __result.actorsScale = frames < 4 ? 1.1f : 1.06f;
        __result.supportedSettingSuffixes = new string[] { settingIdSuffix, "wide6", "wide3" };
        __result.settingPlaceholder = ResourceLoader.GetSprite("set_placeholder_" + settingIdSuffix);
        __result.shadowSprite = ResourceLoader.GetSprite("set_framecontainer_shadow_" + settingIdSuffix);
        __result.extrusionSprite = ResourceLoader.GetSprite("set_extrude_" + settingIdSuffix);
        __result.dragBorderSprite = ResourceLoader.GetSprite("set_frame_dragged_" + settingIdSuffix);
        __result.cols = cols;
        __result.rows = rows;
        __result.gutterH = 0.02f;
        __result.gutterW = 0.02f;
        __result.frameSelectorSprite = "ui_frame_selector_" + settingIdSuffix;

        __result.borderSprites = new string[frames];
        var bounds = __result.settingPlaceholder.bounds;
        Vector3 extents = bounds.extents * __result.framesContainerScale;
        extents.z = 0;
        bounds.extents = extents;
        Vector3 framesAnchorPos = __result.framesAnchor.position;
        float yOffset = rows * (extents.y + 0.01f) - 0.01f + framesAnchorPos.y;
        int currentFrame = 0;
        for (int row = 0; row < rows; row++)
        {
            int colsThisRow = cols;
            if (frames % rows != 0 && frames % rows <= row)
            {
                colsThisRow--;
            }
            float xOffset = 0.01f - colsThisRow * (extents.x + 0.01f);
            for (int col = 0; col < colsThisRow; col++)
            {
                int spriteNumber;
                if (frames < 7)
                {
                    spriteNumber = currentFrame + 1;
                }
                else
                {
                    // Just trust me
                    int availableBorders = settingIdSuffix == "wide3" ? 3 : 6;
                    spriteNumber = availableBorders * (col + 1) / (colsThisRow + 1) + 1;
                }
                __result.borderSprites[currentFrame++] = $"set_frame_{spriteNumber}_{settingIdSuffix}";

                bounds.center = new Vector3(extents.x + xOffset, yOffset - extents.y);
                __result.frames.Add(bounds);
                xOffset += extents.x * 2 + 0.02f;
            }
            yOffset -= extents.y * 2 + 0.02f;
        }

        return false;
    }
}
