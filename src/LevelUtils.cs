using Il2CppInterop.Runtime;
using Il2CppSystem.Dynamic.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CustomLevels;

internal class LevelUtils
{
    static bool logEvents = false;

    static int currentSubgoals = 0;
    static int currentDevilGoals = 0;
    public static Dictionary<LevelID, (LevelID, bool)> musicSources = [];
    public static Dictionary<LevelID, (LevelID, bool)> devilMusicSources = [];

    static LevelSpec curlevel;
    public static Dictionary<LevelID, Dictionary<string, Goal>> goalInfos = [];
    public static readonly Dictionary<LevelID, string> filePaths = [];
    static Il2CppSystem.Object GetEnum(Il2CppSystem.Type type, string name)
    {
        try
        {
            return Il2CppSystem.Enum.Parse(type, name);
        }
        catch (Exception e)
        {
            Plugin.logger.LogError(e);
            throw new InvalidOperationException($"{name} was not a valid value");
        }
    }
    static T GetEnum<T>(string name) where T : struct
    {
        if (Enum.TryParse(name, true, out T result))
        {
            return result;
        }
        else
        {
            throw new InvalidOperationException($"{name} was not a valid value");
        }
    }
    public static string FixMusic(string id)
    {
        if (id.StartsWith("music_"))
        {
            bool isLevel;
            LevelID levelID;
            Dictionary<LevelID, (LevelID, bool)> sources;
            if (id.EndsWith("_devil"))
            {
                isLevel = Enum.TryParse(id["music_".Length..^"_devil".Length], true, out levelID);
                sources = devilMusicSources;
            }
            else
            {
                isLevel = Enum.TryParse(id["music_".Length..], true, out levelID);
                sources = musicSources;
            }
            if (isLevel)
            {
                var (newLevelID, isDevil) = sources[levelID];
                if (newLevelID == LevelID.Invalid) { return null; }
                string result = "music_" + newLevelID.ToString().ToLowerInvariant();
                if (isDevil)
                {
                    result += "_devil";
                }
                return result;
            }
        }
        return id;
    }

    static Il2CppSystem.Object SetEventValue(Il2CppSystem.Object target, string[] pathParts, string value)
    {
        var field = target.GetIl2CppType().GetField(pathParts[0]);
        if (field == null)
        {
            throw new InvalidOperationException($"Event data path {pathParts[0]} was invalid");
        }
        var type = field.FieldType;
        if (pathParts.Length != 1 && (type.IsEnum || type.IsPrimitive))
        {
            throw new InvalidOperationException($"Event data path {pathParts[1]} was invalid");
        }
        if (type.IsEnum)
        {
            field.SetValue(target, GetEnum(type, value));
        }
        else if (type.IsPrimitive)
        {
            field.SetValue(target, Il2CppSystem.Convert.ChangeType(value, type));
        }
        else
        {
            var newTarget = SetEventValue(field.GetValue(target), pathParts[1..], value);
            field.SetValue(target, newTarget);
        }
        return target;
    }
    static Goal ProcessEventGoal(string[] line, CustomGoalType goalType)
    {
        var storyEvent = new Event()
        {
            type = GetEnum<ET>(line[0])
        };
        line = line[1..];
        if (line.Length >= 1 && line[0].LastIndexOf('=') == -1)
        {
            storyEvent.source = GetEnum<ActorId>(line[0]);
            line = line[1..];
            if (line.Length >= 1 && line[0].LastIndexOf('=') == -1)
            {
                storyEvent.target = GetEnum<ActorId>(line[0]);
                line = line[1..];
            }
        }
        foreach (string eventSpec in line)
        {
            string[] pathAndValue = eventSpec.Split('=');
            // Check for `value`, `path=path=value`, `=value` and `path=`
            if (pathAndValue.Length != 2 || pathAndValue.Contains(""))
            {
                throw new InvalidOperationException("Event data was not in the form `path.to.field=value`");
            }
            string path = pathAndValue[0];
            string value = pathAndValue[1];
            string[] pathParts = path.Split('.');
            if (new string[] { "type", "frame" }.Contains(path))
            {
                throw new InvalidOperationException($"Event data path {path} was invalid");
            }
            SetEventValue(storyEvent, pathParts, value);
        }
        return new Goal(goalType)
        {
            storyEvent = storyEvent
        };
    }
    static int ProcessGoal(string[] lines, int start, string oldIndent, Goal root)
    {
        if (lines.Length <= start) return start - 1;
        string indent = string.Concat(lines[start].TakeWhile(char.IsWhiteSpace));
        if (!indent.StartsWith(oldIndent) || indent == oldIndent)
        {
            return start - 1;
        }
        for (int i = start; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.All(char.IsWhiteSpace))
            {
                continue;
            }
            if (!line.StartsWith(indent))
            {
                return i - 1;
            }
            string[] lineParts = line[indent.Length..].Split();

            CustomGoalType type = CustomGoalType.Invalid;
            Goal goal = null;
            try
            {
                type = GetEnum<CustomGoalType>(lineParts[0]);
            }
            catch (InvalidOperationException) { }

            if (type == CustomGoalType.Without)
            {
                goal = ProcessEventGoal(lineParts[1..], type);
            }
            else if (type == CustomGoalType.Invalid)
            {
                goal = ProcessEventGoal(lineParts, CustomGoalType.Event);
            }
            else
            {
                goal = new Goal(type);
                i = ProcessGoal(lines, i + 1, indent, goal);
            }
            root.children.Add(goal);
        }
        return lines.Length - 1;
    }
    static Goal AddGoal(string name, GoalType goalType, bool isDevil)
    {
        if (goalType == GoalType.Subgoal && isDevil && currentDevilGoals++ == 3)
        {
            throw new InvalidOperationException("Can't fit more than three devil goals on screen");
        }
        else if (goalType == GoalType.Subgoal && !isDevil && currentSubgoals++ == 3)
        {
            throw new InvalidOperationException("Can't fit more than three subgoals on screen");
        }

        string internalName = $"custom_goal_{curlevel.id}_{curlevel.goals.Count}";
        var goalSpec = Campaign.AddGoal(internalName, name, goalType);
        goalSpec.isDevil = isDevil;

        // I honestly don't know what the arrays in this function do, but leaving them empty seems fine.
        Text.AddText(internalName, name, []);
        goalSpec.description = new TextBlock
        {
            key = internalName,
            values = Array.Empty<Il2CppSystem.Object>()
        };

        var goal = new Goal(CustomGoalType.All);
        goalInfos[curlevel.id][internalName] = goal;
        return goal;
    }
    static int AddGoal(string[] lines, int start, GoalType goalType, bool isDevil = false)
    {
        // Ignore the word "Goal" or "Subgoal" at the start of the line
        string name = string.Join(' ', lines[start].Split().Skip(1));
        return ProcessGoal(lines, start + 1, "", AddGoal(name, goalType, isDevil));
    }
    static void SetFrames(string frameString)
    {
        if (!int.TryParse(frameString, out int frames))
        {
            throw new InvalidOperationException("Frames must be an integer");
        }
        else if (frames <= 0)
        {
            throw new InvalidOperationException("Frames must be greater than 0");
        }
        curlevel.frames = frames;
    }
    static void SetWitchStartsHot()
    {
        // No, I don't know why this has to be set in the toolbox either.
        curlevel.toolbox.Add(new ToolSpec
        {
            witchStartsHot = true
        });
    }
    static int Process(string[] lines, int start)
    {
        string[] line = lines[start].Split();
        switch (line[0])
        {
            case "Frames":
                SetFrames(line[1]);
                return start;
            case "Goal":
                return AddGoal(lines, start, GoalType.Main);
            case "Subgoal":
                return AddGoal(lines, start, GoalType.Subgoal);
            case "DevilGoal":
                return AddGoal(lines, start, GoalType.Subgoal, true);
            case "Actor":
                Campaign.AddActor(GetEnum<ActorId>(line[1]));
                return start;
            case "Setting":
                Campaign.AddSetting(GetEnum<Setting>(line[1]));
                return start;
            case "WitchStartsHot":
                SetWitchStartsHot();
                return start;
            case "Music":
                musicSources[curlevel.id] = (GetEnum<LevelID>(line[1]), line.Length > 2 && line[2] == "Devil");
                return start;
            case "DevilMusic":
                devilMusicSources[curlevel.id] = (GetEnum<LevelID>(line[1]), line.Length > 2 && line[2] == "Devil");
                return start;
            default:
                throw new InvalidOperationException("Unknown command: " + line[0]);
        }
    }
    static void ReportError(string message)
    {
        SetFrames("3");
        curlevel.toolbox.Clear();
        curlevel.goals.Clear();
        AddGoal("ERROR: " + message, GoalType.Main, false);
    }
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
    static void EvalGoal(LevelSpec spec, Story story, EvaluatorResult result)
    {
        if (logEvents)
        {
            var logger = Plugin.logger;
            logger.LogMessage("Logging events:");
            foreach (var storyEvent in story.events)
            {
                logger.LogMessage($"{storyEvent.type} {storyEvent.source} {storyEvent.target}"
                    + $"{Stringify(null, storyEvent)} (frame {storyEvent.frame})");
            }
        }

        foreach (var (goalId, goal) in goalInfos[spec.id])
        {
            if (goal.CheckGoal(spec, story, 0) != -1)
            {
                result.SetGoal(goalId);
            }
        }
    }
    public static void LoadLevel(LevelID id, string file)
    {
        logEvents = false;
        try
        {
            foreach(var line in File.ReadLines("./custom_levels/debug_logging"))
            {
                switch (line.TrimEnd())
                {
                    case "Events":
                        logEvents = true;
                        break;
                    default:
                        Plugin.logger.LogError($"Unknown log type {line.TrimEnd()}");
                        break;
                }
            }
        }
        catch (IOException) { }
        Campaign.Begin(id, LevelType.Regular, 3);
        curlevel = Campaign.curlevel;
        currentSubgoals = 0;
        currentDevilGoals = 0;
        goalInfos[id] = [];
        musicSources[id] = default;

        try
        {
            var lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (!line.All(char.IsWhiteSpace))
                {
                    i = Process(lines, i);
                }
            }
            /*string events = ChapterUtils.GetFile("events.txt");
            if (events != null)
            {
                foreach (string line in File.ReadLines(events))
                {
                    if (line == "")
                    {
                        continue;
                    }
                    string[] lineParts = line.Split();
                    var e = new Event()
                    {
                        type = GetEnum<ET>(lineParts[0]),
                        frame = -1
                    };
                    if (lineParts.Length > 1)
                    {
                        e.source = GetEnum<ActorId>(lineParts[1]);
                    }
                    if (lineParts.Length > 2)
                    {
                        e.target = GetEnum<ActorId>(lineParts[2]);
                    }
                    LevelUtils.events.Add(e);
                }
            }*/
        }
        catch (InvalidOperationException ex)
        {
            ReportError(ex.Message);
        }
        catch (IOException)
        {
            ReportError("File deleted, renamed, or otherwise inaccessible");
        }
        catch (IndexOutOfRangeException)
        {
            ReportError("Could not parse file");
        }

        Campaign.SetEval(DelegateSupport.ConvertDelegate<GoalsEvaluator>(EvalGoal));
        Campaign.End();

        // Verify whether old solutions still work, if not then erase them
        var solutions = Storyteller.game.savegame.solutions;
        for (var i = 0; i < solutions.Count; i++)
        {
            var goal = solutions[i];
            // "current" is the state of the puzzle when the player last saw it,
            // not really a solution as such
            if (goal.levelId == id && goal.goalId != "current")
            {
                var story = Solver.Solve(goal.layout, curlevel.toolbox);
                var evalResult = new EvaluatorResult();
                EvalGoal(curlevel, story, evalResult);
                if (!evalResult.goals.Contains(goal.goalId))
                {
                    solutions.RemoveAt(i);
                    i--;
                }
            }
        }
    }
}
