using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CustomLevels;

internal class AnimationUtils
{

    public static Dictionary<string, Il2CppReferenceArray<FrameSpec>> cache = [];
    public static Dictionary<string, Dictionary<string, Il2CppReferenceArray<FrameSpec>>> chapterCache = [];

    static float ParseFloat(string s)
    {
        return float.Parse(s, NumberFormatInfo.InvariantInfo);
    }

    static int ParseAnim(Dictionary<string, Il2CppReferenceArray<FrameSpec>> currentCache, string path, string[] lines, int i)
    {
        Texture2D tex = new(0, 0);
        string id = lines[i++];
        tex.LoadImage(File.ReadAllBytes($"{path}/{id}.png"), true);
        List<FrameSpec> frames = [];
        List<FrameDetail> details = null;
        while (i < lines.Length && char.IsWhiteSpace(lines[i][0]))
        {
            string[] info = lines[i++].Trim().Split();
            if (char.IsDigit(info[0][0]))
            {
                float rectX = ParseFloat(info[0]);
                float rectY = ParseFloat(info[1]);
                float width = ParseFloat(info[2]);
                float height = ParseFloat(info[3]);
                float pivotX = ParseFloat(info[4]);
                float pivotY = ParseFloat(info[5]);

                width = width < tex.width - rectX ? width : tex.width - rectX;
                height = height < tex.height - rectY ? height : tex.height - rectY;
                var sprite = Sprite.Create(tex, new Rect(rectX, rectY, width, height), new Vector2(pivotX, pivotY), 614);
                frames.Add(new FrameSpec()
                {
                    sprite = sprite,
                    details = Array.Empty<FrameDetail>(),
                    padding = 20,
                    ppu = 614
                });
                details = [];
            }
            else
            {
                details.Add(new FrameDetail
                {
                    id = info[0],
                    transform = new DetailTransform
                    {
                        trans = new(ParseFloat(info[1]), ParseFloat(info[2])),
                        scale = new(ParseFloat(info[3]), ParseFloat(info[4]), 1),
                        rotDeg = ParseFloat(info[5])
                    }
                });
                frames[^1].details = details.ToArray();
            }
        }
        currentCache[id] = frames.ToArray();
        return i;
    }

    public static void LoadAnimations(string chapter, string path)
    {
        Dictionary<string, Il2CppReferenceArray<FrameSpec>> currentCache = [];
        if (chapter == null)
        {
            cache = currentCache;
        }
        else
        {
            chapterCache[chapter] = currentCache;
        }
        string[] lines = [];
        try
        {
            lines = File.ReadAllLines($"{path}/animations.txt");
        }
        catch (IOException) { }
        try
        {
            int i = 0;
            while (i < lines.Length)
            {
                i = ParseAnim(currentCache, path, lines, i);
            }
        }
        catch (IOException)
        {
            Plugin.logger.LogWarning("Couldn't open a custom animation file");
            currentCache.Clear();
        }
        catch (SystemException)
        {
            Plugin.logger.LogWarning("Couldn't process animations.txt");
            currentCache.Clear();
        }
    }
}
