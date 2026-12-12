# Notifications

An in-memory store for notifications with a lifecycle: published, read, dismissed or archived, and finally removed. It lives in `Auxil.Common.Notifications`. `NotificationCenter` decides nothing about how a notification looks. It keeps the data, raises events when something changes, and leaves display to your UI or log.

## Publish a notification

A `Notification` is an immutable record. Only the title is required. `Publish` stores it as active and returns its id, which is a 32-character hex string unless you set `Id` yourself.

```csharp
using Auxil.Common.Notifications;

NotificationCenter center = new(new NotificationCenterOptions { HistoryLimit = 2 });
center.NotificationChanged += (_, e) => Console.WriteLine($"{e.Kind}: {e.Notification.Title}");
center.ActionInvoked += (_, e) => Console.WriteLine($"action {e.Action.Id} on {e.Notification.Title}");

string id = center.Publish(new Notification("Upload finished")
{
    Severity = NotificationSeverity.Success,
    Message = "3 files uploaded",
    Source = "uploads",
    Actions = [new NotificationAction("open", "Open folder"), new NotificationAction("delete", "Delete files", isDestructive: true)],
    Tags = ["files"],
    Metadata = ImmutableDictionary<string, string>.Empty.Add("count", "3"),
});
// Added: Upload finished
```

The properties you can set when publishing:

- `Id`: a fixed id, such as `"disk"`. Publishing a second notification with an id that is still stored throws `ArgumentException`.
- `Title` (required), `Message`, `Source`, `Category`.
- `Severity`: `Information` (the default), `Success`, `Warning` or `Error`.
- `ExpiresAt`: when the notification may be pruned.
- `Actions`, `Tags` and `Metadata`. Action ids must be unique, tags must be non-blank and unique, and metadata keys must be non-blank. A blank title or a duplicate throws `ArgumentException`.

The centre fills in `Sequence`, `CreatedAt`, `UpdatedAt`, `IsRead`, `Status` and `DismissReason`. These cannot be set by the publisher.

## Read the current state

`Active`, `History` and `All` are immutable snapshots in insertion order. `TryGetValue` looks one up by id. Each `Notification` is a snapshot, so an old copy does not change when the notification does.

```csharp
Console.WriteLine($"{center.Active.Length} {center.History.Length} {center.Count}");   // 1 0 1
```

## Read, update and act

`MarkRead` and `MarkUnread` return `true` only when the state actually changed. `Update` replaces the content of a notification and keeps its id, status, read state and creation time. It returns `false` when the id is unknown. `InvokeAction` raises `ActionInvoked` when the notification and action exist. The centre does not run anything: your handler decides what the action means.

```csharp
center.MarkRead(id);                           // ReadStateChanged: Upload finished
center.MarkRead(id);                           // False, already read
center.InvokeAction(id, "open");               // action open on Upload finished
center.InvokeAction(id, "nope");               // False, no such action
center.Update(id, new Notification("Upload finished (3 files)") { Severity = NotificationSeverity.Success });
                                               // Updated: Upload finished (3 files)
```

## Dismiss, archive and remove

Dismissing moves an active notification to history with a reason (`User` by default; also `Expired`, `Replaced` and `SourceClosed`). Archiving moves an active or dismissed notification to history and clears the reason. Both return `false` when there is nothing to do.

```csharp
center.Dismiss(id);                            // Dismissed: Upload finished (3 files)
if (center.TryGetValue(id, out Notification? stored))
{
    Console.WriteLine($"{stored.Status} {stored.DismissReason} {stored.IsHistory} {stored.IsRead}");
}
// Dismissed User True True
center.Dismiss(id);                            // False, no longer active
center.Archive(id);                            // Archived: Upload finished (3 files)
```

`Remove(id)` deletes one notification from active or history. `ClearHistory()` removes every dismissed and archived record and returns how many it removed. Active notifications are never touched by it.

```csharp
center.Publish(new Notification("Disk almost full") { Id = "disk", Severity = NotificationSeverity.Warning });
Console.WriteLine(center.ClearHistory());      // 1
Console.WriteLine(center.Count);               // 1
```

### History limit

`NotificationCenterOptions.HistoryLimit` is the number of dismissed and archived records kept. The default is 100 and `0` means no limit. When the limit is passed, the oldest history records are removed and a `Removed` change is raised for each.

## Expiry

Set `ExpiresAt` and call `PruneExpired` now and then, for example from a timer. It dismisses every active notification whose time has passed, with the reason `Expired`, and returns how many. Pass a time to check against it, or leave it out to use the centre's clock. `Notification.IsExpired(now)` answers the same question for one notification.

```csharp
NotificationCenter center = new();
DateTimeOffset start = DateTimeOffset.UtcNow;
string id = center.Publish(new Notification("Session expires soon") { ExpiresAt = start.AddMinutes(5) });

center.PruneExpired();                         // 0
center.PruneExpired(start.AddMinutes(10));     // 1
if (center.TryGetValue(id, out Notification? n))
{
    Console.WriteLine($"{n.Status} {n.DismissReason} {n.IsExpired(start.AddMinutes(10))}");
}
// Dismissed Expired True
```

## Change events

`NotificationChanged` carries a `NotificationChangeKind` and the snapshot after the change. The kinds are `Added`, `Updated`, `ReadStateChanged`, `Dismissed`, `Archived` and `Removed`. Dismissing or archiving past the history limit raises the `Removed` events for the trimmed records after the `Dismissed` or `Archived` one.

## Options and threading

- `HistoryLimit` (default 100) and `TimeProvider` (default `TimeProvider.System`). Pass your own `TimeProvider` to control `CreatedAt`, `UpdatedAt` and expiry in tests.
- The centre is thread-safe: every operation takes an internal lock. Events are raised after the lock is released, on the thread that made the change, so a handler may call back into the centre.
