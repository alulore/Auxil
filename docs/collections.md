# Collections

`Auxil.Collections` holds small stateful pieces for "what happened recently", "what is due when" and "what is this number right now": a bounded list of recent items, cooldowns, rechargeable charges, meters that fill and drain, values with layers of changes, and a timeline of scheduled items. `Auxil.Common` adds `Tags<T>` and `TagQuery<T>` for sets of labels and rules over them.

None of these types is thread-safe.

Each type can save and restore its state through a plain `*State` record (`RecentListState<T>`, `CooldownsState<TKey>`, `ChargesState`, `MeterState`, `LayeredValueState<TKey>`, `TimelineState<T>`, `TagsState<T>`), which you can serialise however you like. See [Core types](core-types.md) and [JSON](json.md) for related pieces.

## Time: the `currentTime` you pass in

Methods that depend on time take a `currentTime`. **It is a number you keep yourself.** Start it at 0, count it up, and pass it in. Nothing here reads a clock or runs in the background.

```csharp
double currentTime = 0;
Meter stamina = new(min: 0, max: 100, value: 40, rate: 5, currentTime);

currentTime += 4;                                // 4 seconds, or 4 turns, went by
double value = stamina.ValueAt(currentTime);     // 60
```

Only the line that counts it up depends on where your code runs:

| Where | How to count up |
| --- | --- |
| Godot | `currentTime += delta;` in `_Process(double delta)` |
| Unity | `currentTime += Time.deltaTime;` in `Update()` |
| Turn-based | `currentTime += 1;` when a turn ends |
| A server or app | set it from a `Stopwatch`, such as `currentTime = watch.Elapsed.TotalSeconds;` |

- **Any unit works**, such as seconds, days or turns, as long as every call on one object uses the same one. Names such as `duration`, `rechargeTime` and `rate` use that unit too.
- **To pause**, stop counting up. **To skip ahead**, add a lot at once: the answer is worked out from the time, however rarely you ask.
- **Save `currentTime` with the states.** If it starts at 0 again after loading, everything that was due stays away for too long, and `Charges` and `Meter` refuse a time before their last change.
- `endsAt` is a moment on the same clock. For something that lasts 20, write `endsAt: currentTime + 20`.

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
reminders.Start("backup-report", currentTime: 10, duration: 3);
bool ready = reminders.IsReady("backup-report", 11.5);      // false
double left = reminders.Remaining("backup-report", 11.5);   // 1.5
bool later = reminders.IsReady("backup-report", 13);        // true, ready exactly at its end time
bool unknown = reminders.IsReady("other", 0);               // true, never started
```

Starting a key again replaces its cooldown. A negative or non-finite duration throws `ArgumentOutOfRangeException`. Ended cooldowns stay stored until you call `RemoveExpired(currentTime)`, so call it now and then in a long-running process. `Clear(key)` and `ClearAll()` end cooldowns at once. Save with `ToState()` and restore with `Cooldowns<TKey>.FromState`.

## Charges

`Charges` is a number of uses where one comes back every `rechargeTime`: three exports per hour, three retries that refill one by one.

```csharp
Charges exports = new(max: 3, rechargeTime: 1, currentTime: 0);
bool used = exports.TryUse(0, 3);               // true, all three used at time 0
int at05 = exports.Available(0.5);              // 0
int at25 = exports.Available(2.5);              // 2
double wait = exports.NextChargeIn(2.5);        // 0.5
bool again = exports.TryUse(2.5);               // true
double wait2 = exports.NextChargeIn(2.5);       // 0.5, using a charge does not reset the wait
int at3 = exports.Available(3);                 // 2
```

Recharging is worked out from the times you pass, so it is exact however rarely you ask. The wait for the next charge only starts again when a charge is used from full. `TryUse(currentTime, count)` uses several charges or none. `Refill(currentTime)` fills them.

Time may not go backwards: `TryUse` or `Refill` with a `currentTime` earlier than the last use or refill throws `ArgumentOutOfRangeException` ("Time cannot go back past the last use or refill."). `Available` and `NextChargeIn` only read, so they can be asked about any later time.

`ToState()` gives a `ChargesState` with `Max`, `RechargeTime`, `Count`, `NextChargeAt` and `SyncedAt`. `Charges.FromState` restores it.

## Meter

`Meter` is a number between a minimum and a maximum that fills or drains by itself: stamina, hunger, fuel, a rate limit measured in bytes.

```csharp
Meter stamina = new(min: 0, max: 100, value: 40, rate: 5, currentTime: 0);
double at4 = stamina.ValueAt(4);              // 60
bool jumped = stamina.TrySpend(30, 4);        // true, 30 left
stamina.SetRate(-2, 4);                       // now it drains
double at10 = stamina.ValueAt(10);            // 18
double? empty = stamina.TimeUntil(0, 10);     // 9
double taken = stamina.Take(50, 10);          // 18, all it had
```

- `TrySpend` spends the whole amount or nothing, like the cost of a spell. `Take` takes what is there, like damage, and says how much. `Add` does the same up to the maximum.
- `TimeUntil(target, currentTime)` is null when the value will never get there. Waiting that long is always enough, so it suits a `Timeline` entry.
- `FractionAt` goes from 0 to 1, for a bar on screen.
- `SetRate` and `SetRange` change the meter from that moment. A value outside a new range moves to its nearest end.

The value is worked out from the last change, so it does not depend on how often you ask, and reading it never changes it. Time may not go back past the last change. Use `Charges` for whole uses that come back one by one.

## LayeredValue

`LayeredValue<TKey>` is a base number with named changes on top, which can end by themselves: a speed with boots and a potion, a price with a discount for a week. It can say where the result comes from.

```csharp
LayeredValue<string> speed = new(10);
speed.Add("boots", 3);
speed.Add("blessing", 1, endsAt: 20);
speed.AddPercent("rage", 50, endsAt: 8);

double at5 = speed.ValueAt(5);              // 21, which is (10 + 3 + 1) and half as much again
string why = speed.Explain(5);              // "10, boots +3, blessing +1, rage +50%"
double? next = speed.NextChangeAfter(5);    // 8, when rage ends
double at8 = speed.ValueAt(8);              // 14
speed.Remove("boots");
double at20 = speed.ValueAt(20);            // 10, exactly the base again
```

- **Amounts first, then percentages.** Percentages are added together, so two layers of 10% make 20%, and together they never take away more than 100%. The order you add layers in makes no difference.
- **One layer per key.** Adding a key again replaces its layer, whichever kind it was. Use two keys, such as `"ring"` and `"ring bonus"`, when both should count.
- **A layer stops counting exactly at `endsAt`.** It stays stored until `RemoveExpired(currentTime)`.
- `Base` can be set at any time, such as on a new level. `LayersAt` lists the layers that count, for your own wording.

The key can be text, an id or your own type. In JSON, `LayeredValueState<TKey>` needs a key type your serialiser can write.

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

The timeline does not know what time it is. `TakeDue(currentTime)` returns and removes everything due at or before `currentTime`. An item added with a time in the past is due at the next take. `Cancel` returns `false` for a handle that was already taken or cancelled. A `TimelineHandle` is only meaningful for the timeline that made it, and stays valid after save and load.

`ToState()` and `Timeline<T>.FromState` keep the order and the ties. `Clear()` removes every item, and old handles never cancel new items.

## Graph

Items with one-way links between them: skills that need other skills, recipes made from other recipes, quests that open quests, or the lines of a conversation. A link goes from what comes first to what comes after it.

```csharp
Graph<string> skills = new();
skills.Link("mining", "smithing");   // mining comes before smithing
skills.Link("smithing", "armour");
skills.Link("herbs", "potions");

skills.Ready(done: ["mining"]);      // smithing, herbs
skills.Before("armour");             // mining, smithing: all that it needs
skills.After("mining");              // smithing, armour: all that it leads to
skills.InOrder();                    // mining, smithing, armour, herbs, potions
```

`Previous` and `Next` give only the items one link away. Lists are in the order the items were added, so they are the same on every run.

Loops are allowed, because a conversation may come back to an earlier line. When yours must not have one, check it when the game loads:

```csharp
IReadOnlyList<string>? loop = skills.FindLoop();   // null, or for example mining, smithing, armour, mining
```

`InOrder` cannot work with a loop, so it throws and names it. `UnreachableFrom("start")` finds the lines of a conversation or the rooms of a dungeon that nobody can get to.

`T` can be a name, an id, an enum or your own type. `ToState()` gives a plain record, and `Graph<T>.FromState(state)` restores it.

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
