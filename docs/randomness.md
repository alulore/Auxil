# Randomness

`Auxil.Randomness` gives you random numbers that repeat. The same seed gives the same results on every platform, runtime and .NET version, because nothing depends on `System.Random` or the platform's maths library. Reach for it when a result must be rebuilt later: generated levels, test data, replays, previews that must match the server, or anything saved by seed instead of by value.

Related pages: [Maths](maths.md) for exact trigonometry, [Procedural](procedural.md) for noise built on seeds, and [Collections](collections.md) for cooldowns and recent lists.

## Seed

A `Seed` is a fixed starting point. `Seed.From` hashes text, and `At` narrows the seed by one key at a time, so each user, file or level gets its own repeatable stream. Keys can be strings or whole numbers. Order matters when keys are chained. `Seed` is an immutable struct and safe to share between threads.

```csharp
using Auxil.Randomness;

Seed seed = Seed.From("level-3").At("user-42", "loot", 12);
int damage = seed.Range(1, 7);     // 4, the same on every machine
ulong raw = seed.Value;            // 4284442696725809199
bool same = Seed.From("a").At("x").At("y") == Seed.From("a").At("y").At("x");   // false
```

`Seed.Fresh()` makes an unpredictable seed from the system random number generator. Use it to start something new, then save `Value` so you can replay it.

A seed also answers single questions directly: `Double()`, `Float()`, `Range(...)`, `Chance(p)` and `Bell(mean, spread)`. Each returns what the first call on a fresh `Dice` from that seed would. Use these when you need one value per key and no stream.

## Dice

`Dice` is a stream of rolls from a seed. Every call moves it forward, so the same seed and the same calls in the same order give the same rolls. `Dice` is not thread-safe: give each thread its own.

```csharp
Dice dice = seed.Dice();
double height = dice.Bell(170.0, 8.0);      // 154.445..., a bell curve around 170
int pick = dice.Range(0, 10);               // 4, from 0 up to but not including 10
bool lucky = dice.Chance(0.25);             // false, true one time in four
double unit = dice.Double();                // 0.0565..., from 0 up to but not including 1
```

`Bell` is approximately normal and is built from integer sums, so it matches everywhere. It never lands more than 6 spreads from the mean. There is a `double` and a `float` overload, and whole-number arguments such as `Bell(170, 8)` pick the `float` one, so write `170.0` when you want a `double`. `Range` has overloads for `int`, `long`, `double` and `float`, and throws `ArgumentOutOfRangeException` when the upper bound is not above the lower one.

### Picking and shuffling

The results below come from a fresh `seed.Dice()`.

```csharp
string[] colours = ["red", "green", "blue"];
string colour = dice.Pick(colours);                                   // "green"
string tier = dice.Weighted(["common", "rare"], s => s == "rare" ? 1 : 9);   // "common", rare is chosen 1 in 10
List<int> cards = [1, 2, 3, 4, 5];
dice.Shuffle(cards);                                                  // 2, 4, 5, 3, 1
```

`Pick` and `Weighted` throw `ArgumentException` for an empty list. `Weighted` also throws when a weight is negative or not finite, or when the total is not positive.

### Saving and restoring

`Dice.Save()` captures the seed and how many draws were made. `Dice.Load` continues from there.

```csharp
DiceState saved = dice.Save();
double next = dice.Double();
Dice again = Dice.Load(saved);
bool match = again.Double() == next;        // true
```

`dice.Position` is the number of draws so far. `dice.AsRandom()` wraps the dice as a `System.Random`, for code that only accepts one.

## ShuffleBag

A `ShuffleBag<T>` hands out every item once per round in shuffled order, so nothing repeats until the round ends. When a new round starts, its first picks avoid the most recent ones. Use it for tips, greeting lines, rotating banners or test data where plain random choice feels repetitive.

The results below come from a fresh `seed.Dice()`.

```csharp
ShuffleBag<string> tips = new(["Save often", "Use tags", "Check logs"], dice);
string first = tips.Next();     // "Save often"
string second = tips.Next();    // "Check logs"
int left = tips.Remaining;      // 1
```

Six calls to `Next()` gave `Save often`, `Check logs`, `Use tags`, `Check logs`, `Use tags`, `Save often`. Each round of three contains each tip once, and the new round did not begin with the tip that ended the old one.

`Next(allowed)` draws the first remaining item that passes the filter. `TryNext` returns `false` instead of throwing when nothing can be drawn. Items must be unique. You can pass `avoidRecent` to choose how many recent draws a new round avoids, and a comparer to decide when two items are the same.

The bag does not own the dice. To save a bag, save both:

```csharp
ShuffleBagState<string> bagState = tips.Save();
DiceState diceState = dice.Save();
ShuffleBag<string> restored = ShuffleBag<string>.Load(bagState, Dice.Load(diceState));
```

## FairChance

`FairChance` is a hit chance that rises after each miss and resets after a hit. The long-run hit rate equals the chance you ask for, but long dry spells cannot happen. Use it for rewards, retries with jitter, A/B prompts or anything where "bad luck" streaks annoy people.

```csharp
FairChance reward = new(0.1, dice);
bool hit = reward.Roll();                   // false
double now = reward.CurrentChance;          // 0.0295..., higher after the miss
long longest = reward.MaxMisses;            // 67, the longest possible miss streak
```

Over 100,000 rolls at 0.1, a `FairChance` hit 9,932 times and its longest run of misses was 33. A plain `dice.Chance(0.1)` hit 9,996 times and its longest run was 97. The chance must be from `FairChance.MIN_CHANCE` (1e-6) up to 1, or the constructor throws `ArgumentOutOfRangeException`. For rarer events use `Dice.Chance`.

`Save()` and `Restore(state)` keep the miss count. Save the dice as well. `Reset()` forgets the misses.

## DrawPile

`DrawPile<T>` is a pile of items with counts and card-style moves: draw, discard, put on top or bottom, shuffle in. Items can repeat. When the pile runs out, the discards are reshuffled into it unless you turn `autoReshuffle` off.

```csharp
DrawPile<string> pile = new(Seed.From("pile").Dice());
pile.Add("A", 2);
pile.Add("B");
pile.Shuffle();
IReadOnlyList<string> hand = pile.Draw(2);      // ["A", "A"]
pile.Discard("A");
int drawn = pile.DrawCount;                     // 1
int discarded = pile.DiscardCount;              // 1
```

`Peek()` looks at the top without taking it. `PutOnTop`, `PutOnBottom` and `ShuffleIn` place an item. `Save()` and `DrawPile<T>.Load` keep the pile; save the dice too.

## BagSet

`BagSet<TKey, T>` keeps one shuffle bag per key, made on first use from a seed. Use it when many separate things each need their own no-repeat rotation.

```csharp
BagSet<string, string> bags = new(Seed.From("bs"));
string a = bags.Next("greetings", ["Hello", "Hi", "Hey"]);     // "Hello"
string b = bags.Next("greetings", ["Hello", "Hi", "Hey"]);     // "Hey"
```

`Forget(key)` drops a key's bag. `Save()` and `BagSet<TKey, T>.Load` keep every bag.

## StableHash

`StableHash` turns text and numbers into a `ulong` that is the same on every machine. It is not `string.GetHashCode`, which changes between runs. Use it to key a roll to a thing without keeping a `Dice` around, or to make short readable ids.

```csharp
ulong mood = StableHash.Of(seed.Value, "user-42", "mood", 12);    // 18358888278668482373
double unit = StableHash.ToUnit(mood);                           // 0.9952373278075515, always below 1
string id = StableHash.ToShortId(mood);                          // "zv3xz7"
string longer = StableHash.ToShortId(mood, 10);                  // "zv3xz7nh3r"
string colour = StableHash.Pick(colours, "invoice-1001");        // "green", always the same for this key
```

`ToShortId` uses `0-9` and `a-z` without `i`, `l`, `o` and `u`, so ids are easy to read aloud. The length can be 1 to 13. With 6 characters, two different things share an id about once in a billion; with tens of thousands of ids a clash somewhere becomes likely, so use a longer id for large sets.
