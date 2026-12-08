# CustomLevels
This is a mod for the game Storyteller, to add the ability to load custom levels. Right now there is no in-game editor, you need to use a text editor if you want to create your own levels. The custom levels page is placed after the epilogue.

## Installation instructions:
* Download the correct version of BepInEx. You will need Bleeding Edge #790 rather than the release version, for those who know what that means. The windows link is [here](https://builds.bepinex.dev/projects/bepinex_be/790/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.790%2B4e98359.zip), the mac link is [here](https://builds.bepinex.dev/projects/bepinex_be/790/BepInEx-Unity.IL2CPP-macos-x64-6.0.0-be.790%2B4e98359.zip).
* Install BepInEx by following [these instructions](https://docs.bepinex.dev/articles/user_guide/installation/index.html). Ignore the bit at the start about about downloading, since you've already done that.
* Download the latest version of this mod from [the releases page](https://github.com/plokmijnuhby/StorytellerCustomLevels/releases) (CustomLevels.dll, not the source code). Put it in the folder "BepInEx/plugins". Run the game, and the mod should load and create a folder called "custom_levels" in the game root. You can then add levels into this folder and they will immediately be detected by the mod.
* You may optionally choose to disable the BepInEx console. To do this, open the config file, find the `Logging.Console` section, and change the line `Enabled = true` to `Enabled = false`, and save the file.

## Making levels
While creating levels, it is strongly recommended to set event_logging to true in the CustomLevels.cfg file.

The level format consists of a series of commands. While creating leveTo explain the format, here's a sample level - you might recognise it:
```
Frames 6
Music OthelloLigeia
Goal A Murder
    Murders Ligeia None
Subgoal ...of a married couple
    Murders None Edgar
    Murders target=Eleonora
Setting Marriage
Setting Poison
Setting Study
Actor Edgar
Actor Eleonora
Actor Ligeia
```
The level consists of a series of commands in order. The possible commands are:

* `Goal <text>` specifies that a goal for the story should be present with the given text.
* `Subgoal <text>` is as above, but a subgoal instead.
* `DevilGoal <text>` creates a Devil goal for the level, which will appear if the devil is released.
* `Music <level>` specifies that the music from the given level should be used. `Music <level> Devil` specifies that music from the devil variant of the level should be used.
* `DevilMusic <level>` (or `DevilMusic <level> Devil`) specifies music for the devil version of the level.
* `Frames <n>` specifies that `n` frames should be used.
* `Actor <actor>` specifies a specific actor that can be placed.
* `Setting <setting>` specifies a setting that can be placed in a frame.
* `WitchStartsHot` specifies that, if present, the witch should begin the story as a young woman.

To specify how goals or subgoals work, you will need to give a list of events that the goal is checking for.
For simple goals like the ones we see here, the goal will be completed only if all the events are found.
All events can be specified in the form `<event> path.to.data=value path.to.data=value ...`,
where `path.to.data` indicates how to find a piece of data for a given event, and `value` is the required value.
The most useful fields are `source` and `target`, which can be set to actors. Since these are so useful,
if you don't specify paths for the first two values they will be assumed to be the source and target.
You can specify that the source or target is valid using None, so `Murders Ligeia None` implies that Isobel
(who is internally called `Ligeia`) murdered someone, but it doesn't matter who.
If you specify only one actor, this will be assumed to be the source and the target will be set to `None`,
so `Murders Ligeia None` is equivalent to simply `Murders Ligeia`.

For some events, like `Idling`, only one actor is involved. In this case, it will be as if the source and the target are the same.

There are four commands that can affect the way goals are checked - `SEQUENCE`, `ALL`, `ANY` and `WITHOUT`. The `SEQUENCE` command specifies that events must occur in the order specified; the `ALL` command specifies that all events must occur, in any order; the `ANY` command specifies that only one of the given events needs to occur; and the WITHOUT command specifies that the event must NOT occur at any point. To understand these, it's best to look at [the example levels](./examples).

To see possible values for the arguments, you will probably need to consult [the enums directory](./enums). This gives possible values for actor, event, level, and setting names. Some of these names are quite different to the name the game actually displays.

Each subfolder in the `custom_levels` folder will be turned into a chapter. If there are no subfolders, then the `custom_levels` folder itself will become a chapter, and levels can be placed in the chapter directly. 
