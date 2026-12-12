# Files

Helpers for the file system: copying directory trees, watching a directory for changes, and picking newline sequences. Everything is in `Auxil.Utilities`. `NewLine` uses the `NewLineCharacter` enum from `Auxil.Common.Text`.

## Copy a directory

`FileUtility.CopyDirectory` copies a tree, including subfolders, and never deletes anything in the destination. It returns `false` instead of throwing when there is nothing to do: the source does not exist, or the destination already exists and `overwrite` is `false`. Copying a folder into itself or into one of its own subfolders throws `ArgumentException`.

The examples on this page use these folders:

```csharp
using Auxil.Utilities;

DirectoryInfo root = Directory.CreateTempSubdirectory();
string src = Directory.CreateDirectory(Path.Combine(root.FullName, "src")).FullName;
string dst = Path.Combine(root.FullName, "dst");
string missing = Path.Combine(root.FullName, "missing");
string watched = Directory.CreateDirectory(Path.Combine(root.FullName, "watched")).FullName;
```

```csharp
FileUtility.CopyDirectory(src, dst);                    // True
FileUtility.CopyDirectory(src, dst);                    // False, dst already exists
FileUtility.CopyDirectory(src, dst, overwrite: true);   // True
FileUtility.CopyDirectory(missing, dst);                // False, source not found
```

```csharp
try { FileUtility.CopyDirectory(src, Path.Combine(src, "inner")); }
catch (ArgumentException) { /* destination is inside the source */ }
```

`CopyDirectoryAsync` does the same with streams and takes a `CancellationToken`. It checks the token between files.

```csharp
bool copied = await FileUtility.CopyDirectoryAsync(src, Path.Combine(root.FullName, "backup"));   // True
```

## Watch a directory

`FileWatcher` wraps `FileSystemWatcher` and delivers changes in batches. It waits until the directory has been quiet for the debounce time (100 ms by default), then raises one `Burst` event with every change since the last one. This turns the usual flood of duplicate events from a single save into one list.

```csharp
FileWatcherOptions options = new()
{
    Debounce = TimeSpan.FromMilliseconds(200),
    IgnoredPaths = ["bin", "obj"],
};
using FileWatcher watcher = new(watched, options);
TaskCompletionSource<FileWatcherBurstEventArgs> burst = new();
watcher.Burst += (_, e) => burst.TrySetResult(e);
watcher.Error += (_, e) => Console.WriteLine($"error: {e.Exception.Message} overflow={e.IsBufferOverflow}");
watcher.Start();
// watcher.IsRunning is True

File.WriteAllText(Path.Combine(watched, "notes.txt"), "hello");
Directory.CreateDirectory(Path.Combine(watched, "obj"));
File.WriteAllText(Path.Combine(watched, "obj", "cache.bin"), "x");

FileWatcherBurstEventArgs result = await burst.Task;
foreach (FileWatcherEventArgs change in result.Events)
    Console.WriteLine($"{change.Kind} {change.RelativePath} dir={change.IsDirectory}");
// Created notes.txt dir=False
// Changed notes.txt dir=False

watcher.Stop();
```

The file in `obj` produced no events because of `IgnoredPaths`. Writing one new file gave a `Created` and a `Changed` event in the same batch.

Each `FileWatcherEventArgs` has:

- `Kind`: `Created`, `Changed`, `Deleted` or `Renamed` (`FileWatcherEventKind`).
- `FullPath` and `RelativePath`. The relative path is relative to the watched directory and always uses `/`.
- `OldFullPath` and `OldRelativePath`, set for `Renamed` only.
- `IsDirectory`, a best-effort check made when the event arrives. It is not reliable for deleted paths.

### Options

`FileWatcherOptions` is set with object initialisers:

- `Debounce`: how long the directory must stay quiet before a batch is delivered. Default 100 ms.
- `IncludeSubdirectories`: default `true`.
- `IgnoredPaths`: relative paths to leave out, compared without regard to case. An entry matches a path that equals it or starts with it followed by `/`, so `bin` ignores everything under `bin`, and `src/generated.cs` ignores one file.
- `Filter`: a wildcard such as `*.txt` applied by the operating system. See the caveat below.
- `NotifyFilters`: the kinds of activity to observe. Default is file names, directory names and last write time.
- `InternalBufferSize`: the operating system buffer in bytes. Default 8192. Raise it when events are lost.

### The Filter caveat

The operating system applies `Filter` to folders as well as files. With `Filter = "*.txt"`, creating or renaming a folder is not reported, and neither are the `.txt` files that come with it. Keep the default `*` if you need to see folder changes and use `IgnoredPaths` to exclude what you do not want.

### Errors

The `Error` event reports failures of the underlying watcher. When `IsBufferOverflow` is `true`, events were lost because changes arrived faster than they could be read. Treat that as a signal to rescan the directory, or raise `InternalBufferSize`.

### Lifecycle and threading

- `Start()` throws `DirectoryNotFoundException` if the directory does not exist. Calling it while running does nothing.
- `Stop()` delivers any pending changes as a last batch, then stops. `Dispose()` does the same and releases resources. Neither does anything harmful when called twice.
- `Burst` and `Error` are raised one at a time on a background thread, never on the thread that changed the files.
- Keep handlers short. Do not call `Stop()` or `Dispose()` from inside a handler.
- An exception thrown by a handler is written to `Trace` and does not stop the watcher or the other handlers.

## Newline sequences

`NewLine` holds the three newline strings and resolves a `NewLineCharacter` to one of them. Passing `None` or any other value that is not a concrete style throws `ArgumentOutOfRangeException`.

```csharp
NewLine.LineFeed;                                             // "\n"
NewLine.CarriageReturn;                                       // "\r"
NewLine.CarriageReturnLineFeed;                               // "\r\n"
NewLine.GetCharacterByType(NewLineCharacter.CarriageReturnLineFeed).Length;   // 2
```

```csharp
try { NewLine.GetCharacterByType(NewLineCharacter.None); }
catch (ArgumentOutOfRangeException) { /* None is not a newline */ }
```

The string extensions in [Extensions](extensions.md) can detect the newline style of a text (`GetNewLineType`).
