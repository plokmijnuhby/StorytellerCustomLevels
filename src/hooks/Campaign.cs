using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CustomLevels.hooks;

[HarmonyPatch(typeof(Campaign), nameof(Campaign.LoadCampaign))]
internal class Campaign_LoadCampaign
{
    static string[] lastChapters = [];
    static Dictionary<string, (DateTime, Chapter)> chapterPaths = [];

    public static string[] SplitWhitespace(string x, bool extension = false)
    {
        string name;
        if (extension)
        {
            name = Path.GetFileNameWithoutExtension(x);
        }
        else
        {
            name = Path.GetFileName(x);
        }
        return name.Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries);
    }

    static int Compare(string x, string y)
    {
        if (x == null)
        {
            return y == null ? 0 : -1;
        }
        else if (y == null)
        {
            return 1;
        }
        string xPrefix = SplitWhitespace(x)[0];
        string yPrefix = SplitWhitespace(y)[0];

        // "C10" > "C2"
        int res = xPrefix.Length.CompareTo(yPrefix.Length);
        if (res == 0)
        {
            // "C2" > "C1"
            res = string.Compare(xPrefix, yPrefix, false, CultureInfo.InvariantCulture);
            if (res == 0)
            {
                // "C 2" > "C 1" 
                res = string.Compare(x, y, false, CultureInfo.InvariantCulture);
            }
        }
        return res;
    }
    static FrameSpec[] LoadImage(string filename, string defaultImage)
    {
        byte[] illustration_data = null;
        try
        {
            illustration_data = File.ReadAllBytes(filename);
        }
        catch (IOException)
        {
            return ResourceLoader.GetAnimation(defaultImage);
        }
        Texture2D tex = new(0, 0);
        tex.LoadImage(illustration_data, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 614);
        return [new FrameSpec { sprite = sprite }];
    }
    static void LoadChapter(string path, int id)
    {
        var files = Directory.GetFiles(path, "*.lvl");
        files.Sort(Compare);
        if (files.Length > 9)
        {
            files = files[0..9];
        }

        var chapter_name = SplitWhitespace(path)[^1];

        ResourceLoader.animationCache[$"illustration_{id}"] = LoadImage($"{path}/illustration.png", "illustration_marco");
        ResourceLoader.animationCache[$"CHAPTER_{id}"] = LoadImage($"{path}/CHAPTER_ICON.png", "CHAPTER_LOCKED");

        Campaign.BeginChapter(
            $"chapter_{id}",
            chapter_name,
            $"illustration_{id}",
            $"CHAPTER_{id}",
            chapter_name
        );

        var levelId = (LevelID)(id * 9 + 1);
        foreach (string file in files)
        {
            LevelUtils.LoadLevel(levelId, file);
            string name = SplitWhitespace(file, true)[^1];
            Campaign.AddLevel(name.Replace('_', ' '), levelId++);
        }
        chapterPaths[path] = (Directory.GetLastWriteTimeUtc(path), Campaign.curChapter);
        Campaign.EndChapter();

        AnimationUtils.LoadAnimations($"chapter_{id}", path);
    }
    static bool Prefix()
    {
        Campaign.chapters.Clear();
        Directory.CreateDirectory("./custom_levels");
        AnimationUtils.LoadAnimations(null, "./custom_levels");

        var chapters = Directory.GetDirectories("./custom_levels");
        chapters.Sort(Compare);
        if (chapters.Length == 0)
        {
            chapters = ["./custom_levels"];
        }
        else if (chapters.Length > 21)
        {
            chapters = chapters[0..21];
        }

        if (chapters != lastChapters)
        {
            // We reload absolutely everything.
            // You might think it could be possible to do something more sensible here,
            // but actually we can't because otherwise the level IDs would be wrong
            // and everything would break.

            Campaign.levels = new();
            chapterPaths.Clear();

            // Dummy level, used as a placeholder by other hooks
            Campaign.Begin(LevelID.Invalid, LevelType.Playground, 3);
            Campaign.End();

            for (int chapterId = 0; chapterId < chapters.Length; chapterId++)
            {
                var chapter = chapters[chapterId];
                LoadChapter(chapter, chapterId);                
            }
            lastChapters = chapters;
        }
        else
        {
            for (int chapterId = 0; chapterId < chapters.Length; chapterId++)
            {
                var chapter = chapters[chapterId];
                var chapterData = chapterPaths[chapter];
                if (Directory.GetLastWriteTimeUtc(chapter) == chapterData.Item1)
                {
                    Campaign.chapters.Add(chapterData.Item2);
                }
                else
                {
                    LoadChapter(chapter, chapterId);
                }
            }
        }

        // TODO: Add stamps here?
        // TODO: Meta/stamp/story achievements?

        return false;
    }
}
