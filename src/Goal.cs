using Il2CppInterop.Runtime;
using System;
using System.Collections.Generic;

namespace CustomLevels;

internal enum CustomGoalType
{
    Invalid,
    Event,
    Without,
    All,
    Any,
    Sequence
}


internal class Goal
{
    public CustomGoalType type;
    public Event storyEvent;
    public List<Goal> children = new();

    public Goal(CustomGoalType type)
    {
        this.type = type;
    }
    bool CheckObject(Il2CppSystem.Object o, Il2CppSystem.Object check)
    {
        var type = o.GetIl2CppType();
        if (type.IsEnum || type.IsPrimitive)
        {
            var def = Il2CppSystem.Activator.CreateInstance(type);
            return Il2CppSystem.Object.Equals(check, def) || Il2CppSystem.Object.Equals(check, o);
        }
        foreach (var field in type.GetFields())
        {
            if (field.Name == "frame" && Il2CppType.Of<Event>().Equals(type))
            {
                continue;
            }
            if (!CheckObject(field.GetValue(o), field.GetValue(check)))
            {
                return false;
            }
        }
        return true;
    }
    int FindEvent(Story story, int start)
    {
        for (int i = start; i < story.events.Count; i++)
        {
            if (CheckObject(story.events[i], storyEvent))
            {
                return i;
            }
        }
        return -1;
    }
    public int CheckGoal(LevelSpec spec, Story story, int start)
    {
        while (story.events.Length > start && story.events[start].frame < 0)
        {
            start++;
        }
        switch (type)
        {
            case CustomGoalType.Event:
            {
                return FindEvent(story, start);
            }
            case CustomGoalType.Without:
            {
                return FindEvent(story, 0) == -1 ? start : -1;
            }
            case CustomGoalType.Any:
            {
                int end = -1;
                foreach (var goal in children)
                {
                    int found = goal.CheckGoal(spec, story, start);
                    if (end == -1)
                    {
                        end = found;
                    }
                    else if (found != -1)
                    {
                        end = Math.Min(end, found);
                    }
                }
                return end;
            }
            case CustomGoalType.All:
            {
                int end = start;
                foreach (var goal in children)
                {
                    int found = goal.CheckGoal(spec, story, start);
                    if (found == -1)
                    {
                        return -1;
                    }
                    end = Math.Max(end, found);
                }
                return end;
            }
            case CustomGoalType.Sequence:
            {
                int end = start;
                foreach (var goal in children)
                {
                    end = goal.CheckGoal(spec, story, end);
                    if (end == -1)
                    {
                        return -1;
                    }
                }
                return end;
            }
            default: return -1;
        }
    }
}
