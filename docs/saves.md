# Saves

Two small pieces that keep a player's save safe: `SchemaAdapter` reads saves from older versions of your game, and `SafeFile` writes files so that a crash or a power cut halfway never costs you the save. They live in `Auxil.Saves`, know nothing about each other, and work for settings and data files too.

## Save and load

```csharp
using Auxil.Saves;

public sealed record GameState(string Hero, int Coins);

SchemaAdapter saves = new("my-game.save", current: 1);

SafeFile.Write("save.json", saves.ToJson(new GameState("Mira", 50)));
// {"schema":"my-game.save","version":1,"Hero":"Mira","Coins":50}

SafeFileContent<GameState>? loaded = SafeFile.Read("save.json", text => saves.FromJson<GameState>(text));
GameState game = loaded?.Value ?? new GameState("New hero", 0);   // null: there is no save yet
```

In Godot, turn a `user://` path into a real one first: `ProjectSettings.GlobalizePath("user://save.json")`.

## Change what you save

Say `Coins` was called `Gold` in version 1. Raise the version and add a step that turns the old JSON into the new:

```csharp
SchemaAdapter saves = new SchemaAdapter("my-game.save", current: 2)
    .Step(1, 2, json =>
    {
        json["Coins"] = json["Gold"]?.DeepClone();
        json.Remove("Gold");

        return json;
    });
```

Old saves now load, new ones are written as version 2, and there is no old class to keep. Later you add `.Step(2, 3, ...)` below it. A save from version 1 then runs both.

- JSON without a version counts as version 1, so saves from before you used this load as well.
- Adding something that may be missing needs no new version: give it a default instead.
- A missing step throws the first time the adapter is used, whatever the version of the save, so you notice it before a player does.
- `oldest: 3` drops the steps before version 3 on purpose. Older saves are then refused.
- `Upgrade`, `TryUpgrade` and `Stamp` do the same on a `JsonObject`, for when you read and write the JSON yourself.

### When it cannot be read

`FromJson` throws a `SchemaException` that says why. Its `Problem.Code` is one of these:

| Code | What it means |
| --- | --- |
| `V001` | It is another kind of file. |
| `V002` | A newer version of the game wrote it. |
| `V003` | It is older than the oldest version you still upgrade. |
| `V004` | The schema or version in it is not valid. |
| `V005` | It is not a JSON object. |

## What SafeFile does

`SafeFile.Write` writes the text to `save.json.tmp`, makes sure it is on the disk, and only then swaps it with `save.json`. What was there becomes `save.json.bak`. When writing fails, it throws and the old save is still there.

`SafeFile.Read` gives you the file. When that is missing or damaged, it gives you the backup, which is one save older, and sets `IsBackup` so that you can tell the player.

```csharp
if (loaded is { IsBackup: true })
{
    // "Your last save was damaged. This is the one before it."
}
```

A file is damaged when your reading function throws a `JsonException`, `FormatException` or `InvalidDataException`, or when it is not valid text. Any other exception comes out as it is. So a save made by a newer version of the game is reported and not quietly replaced by an older backup. When the backup is damaged too, you get an `InvalidDataException`.

Delete a save with `SafeFile.Delete`, which removes the backup as well. With `File.Delete` the next read would find the backup.

Writing waits for the disk. If a big save makes your game stutter, make the text first and write it in the background, one write at a time: `await Task.Run(() => SafeFile.Write(path, text));`.
