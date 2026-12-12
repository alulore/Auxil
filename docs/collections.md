# Collections

`Auxil.Collections` holds small stateful collections for "what happened recently" and "what is due when": a bounded list of recent items, cooldowns, rechargeable charges and a timeline of scheduled items. `Auxil.Common` adds `Tags<T>` and `TagQuery<T>` for sets of labels and rules over them.

Every time-based type here takes the time as a number you pass in. It can be seconds, days, turns or ticks, as long as every call on one object uses the same unit. Nothing reads a clock, so the types are deterministic and easy to test. None of them is thread-safe.

Each type can save and restore its state through a plain `*State` record (`RecentListState<T>`, `CooldownsState<TKey>`, `ChargesState`, `TimelineState<T>`, `TagsState<T>`), which you can serialise however you like. See [Core types](core-types.md) and [JSON](json.md) for related pieces.

## RecentList

`RecentList<T>` remembers the last few items, newest first. Adding an item that is already there moves it to the front, so there are no duplicates. Adding to a full list forgets the oldest. `Freshness` turns recency into a number from 0 to 1, which suits "avoid repeating what was just shown".

```csharp
using Auxil.Collections;

RecentList<string> said = new(3);
said.Add("Hello"); said.Add("Hi"); said.Add("Hey"); said.Add("Hello");
double hey = said.Freshness("Hey");        // 0.6666666666666667
double hello = said.Freshness("Hello");    // 1, the newest
double none = said.Freshness("Yo");        // 0, not remembered
int age = said.AgeOf("Hey");               // 1
string order = string.Join(",", said);     // "Hello,Hey,Hi"
```

`Freshness` is `1 - AgeOf(item) / Capacity`. Adding `"Yo"` to the full list forgets `"Hi"`, leaving `Yo,Hello,Hey`. Other members: `Newest` (throws `InvalidOperationException` when empty), `Contains`, `Remove`, `Clear`. The capacity must be at least 1. Operations take time in proportion to the capacity, so keep it small.

`ToState()` lists the items oldest first, and `RecentList<T>.FromState(state)` rebuilds the list.

## Cooldowns

`Cooldowns<TKey>` tracks things that cannot happen again for a while: a reminder that fires at most once a day, a rate limit per user, a notification per topic.

```csharp
Cooldowns<string> reminders = new();
reminders.Start("backup-report", now: 10, duration: 3);
bool ready = reminders.IsReady("backup-report", 11.5);      // false
double left = reminders.Remaining("backup-report", 11.5);   // 1.5
bool later = reminders.IsReady("backup-report", 13);        // true, ready exactly at its end time
bool unknown = reminders.IsReady("other", 0);               // true, never started
```

Starting a key again replaces its cooldown. A negative or non-finite duration throws `ArgumentOutOfRangeException`. Ended cooldowns stay stored until you call `RemoveExpired(now)`, so call it now and then in a long-running process. `Clear(key)` and `ClearAll()` end cooldowns at once. Save with `ToState()` and restore with `Cooldowns<TKey>.FromState`.

## Charges

`Charges` is a number of uses where one comes back every `rechargeTime`: three exports per hour, three retries that refill one by one.

```csharp
Charges exports = new(max: 3, rechargeTime: 1, now: 0);
bool used = exports.TryUse(0, 3);               // true, all three used at time 0
int at05 = exports.Available(0.5);              // 0
int at25 = exports.Available(2.5);              // 2
double wait = exports.NextChargeIn(2.5);        // 0.5
bool again = exports.TryUse(2.5);               // true
double wait2 = exports.NextChargeIn(2.5);       // 0.5, using a charge does not reset the wait
int at3 = exports.Available(3);                 // 2
```

Recharging is worked out from the times you pass, so it is exact however rarely you ask. The wait for the next charge only starts again when a charge is used from full. `TryUse(now, count)` uses several charges or none. `Refill(now)` fills them.

Time may not go backwards: `TryUse` or `Refill` with a `now` earlier than the last use or refill throws `ArgumentOutOfRangeException` ("Time cannot go back past the last use or refill."). `Available` and `NextChargeIn` only read, so they can be asked about any later time.

`ToState()` gives a `ChargesState` with `Max`, `RechargeTime`, `Count`, `NextChargeAt` and `SyncedAt`. `Charges.FromState` restores it.

## Timeline

`Timeline<T>` holds items scheduled for a time and hands them out in time order when they are due. Items due at the same time come out in the order they were added. Add, cancel and take are all O(log n).

```csharp
Timeline<string> schedule = new();
schedule.Add(8.0, "open");
TimelineHandle maintenance = schedule.Add(12.0, "maintenance");
schedule.Add(8.0, "send digest");
double? next = schedule.NextTime;                 // 8
schedule.Cancel(maintenance);                     // true
bool still = schedule.Contains(maintenance);      // false
int early = schedule.TakeDue(7).Count;            // 0
string due = string.Join(", ", schedule.TakeDue(9));   // "open, send digest"
double? empty = schedule.NextTime;                // null
```

The timeline does not know what time it is. `TakeDue(now)` returns and removes everything due at or before `now`. An item added with a time in the past is due at the next take. `Cancel` returns `false` for a handle that was already taken or cancelled. A `TimelineHandle` is only meaningful for the timeline that made it, and stays valid after save and load.

`ToState()` and `Timeline<T>.FromState` keep the order and the ties. `Clear()` removes every item, and old handles never cancel new items.

## Tags

`Tags<T>` is a collection of labels. `Tags<T>.Unique()` works as a set. `Tags<T>.Stackable()` keeps a count for each tag, such as warnings that pile up. The tag type is anything with equality, and you can pass a comparer. Listing and saving use the order tags were first added.

```csharp
using Auxil.Common;

Tags<string> tags = Tags<string>.Unique();
bool first = tags.Add("admin");                 // true
bool duplicate = tags.Add("admin");             // false, a unique set rejects it
tags.Add("active");

Tags<string> warnings = Tags<string>.Stackable();
warnings.Add("warning"); warnings.Add("warning"); warnings.Add("warning");
int count = warnings.Count("warning");          // 3
warnings.Consume("warning");                    // true, removes one occurrence
int left = warnings.Count("warning");           // 2
```

`Remove(tag)` removes a tag whatever its count, `Reset()` removes everything, and `DistinctCount` is the number of different tags. `Has`, `HasAll`, `HasAny` and `HasNone` check tags directly, and `Matches(all, any, none)` checks all three rules at once. An empty list means no requirement of that kind.

```csharp
bool ok = tags.Matches(all: ["admin"], any: ["active", "x"], none: ["banned"]);   // true
```

`ToState()` returns a `TagsState<T>` with `IsStackable` and a `TagCount<T>[]` of tags and counts. `Tags<T>.FromState` restores it.

## TagQuery

`TagQuery<T>` is a fixed rule you build once and check many times. It never changes, so it can be shared across threads, and `Matches` does not allocate. A query matches when every tag of `all` is present, at least one of `any` is present (empty means no requirement), and no tag of `none` is present. A query with no tags matches everything, and a tag in both `all` and `none` can never match.

```csharp
TagQuery<string> canEdit = TagQuery.Create(all: ["admin"], none: ["suspended"]);
bool before = canEdit.Matches(tags);    // true
tags.Add("suspended");
bool after = canEdit.Matches(tags);     // false
```

The `All`, `Any` and `None` properties list the tags of the query. `TagQuery.Create` is the factory on the non-generic `TagQuery` class, so the tag type is inferred from the lists.
