# Pathfinding

Grid pathfinding with eight-way movement. Use it to find routes on tile maps, across several floors, for many agents at once, or on a server that answers many queries in parallel. Everything lives in `Auxil.Pathfinding`.

A route step costs 10 straight and 14 diagonal. Routes never cut a corner: a diagonal step needs both neighbouring tiles it passes to be walkable.

## Maps

`PathMap` is a grid of tiles addressed as (X, Y). X grows to the right, Y grows downwards. Every tile starts walkable. `FromRows` builds a map from text, where `#` is a wall.

```csharp
using Auxil.Pathfinding;

PathMap map = PathMap.FromRows([
    "..........",
    "..........",
    "#########.",
    "..........",
    "..........",
]);
Console.WriteLine($"{map.Width}x{map.Height} {map.IsBlocked(0, 2)} {map.IsBlocked(9, 2)}");
// 10x5 True False

map.SetBlocked(9, 2);               // one tile
map.SetBlocked(0, 0, 3, 2);         // a 3x2 rectangle
map.SetBlocked(9, 2, blocked: false);
```

Reading or changing a tile outside the map throws `ArgumentOutOfRangeException`. `Contains(x, y)` checks first. `PathPoint` is a record struct: `new PathPoint(x, y)`, with an optional third `Layer` argument for stacked maps.

## Finding a route

`Pathfinder` searches a map. `TryFindPath` returns true when a route exists and never throws for bad points. Failures come back as a `PathResult` with a `Status`. `FindPath` returns the result directly.

```csharp
using Pathfinder finder = new(map);
if (finder.TryFindPath(new PathPoint(0, 0), new PathPoint(0, 4), out PathResult route))
{
    Console.WriteLine(route);
    // Found: 5 steps, cost 196, 28 tiles examined
    Console.WriteLine(string.Join(" ", route.Points.Select(p => $"({p.X},{p.Y})")));
    // (0,0) (8,1) (9,2) (8,3) (0,4)
}
```

The map is read live. If you change tiles after creating the pathfinder, the next query sees the change (except for the algorithms that precompute, see below).

`PathResult` carries:

- `Status`, and `Found` as a shortcut for `Status == PathStatus.Found`.
- `Points`: the route from start to goal, inclusive. Empty when nothing was found.
- `Steps`: the number of points. `Cost`: the route cost, 0 when nothing was found.
- `Goal` and `NodesExpanded` (how many tiles the search examined).

| `PathStatus` | Meaning |
| --- | --- |
| `Found` | A route was found. |
| `NoPath` | No route exists. |
| `StartBlocked` | The start tile is blocked. |
| `GoalBlocked` | The goal tile is blocked. |
| `Invalid` | The start or goal lies outside the map. |
| `LimitReached` | `MaxExpansions` ran out, so it is not known whether a route exists. |

```csharp
map.SetBlocked(9, 2);
PathResult none = finder.FindPath(new PathPoint(0, 0), new PathPoint(0, 4));
Console.WriteLine($"{none.Status} {none.Found} {none.Steps}");
// NoPath False 0
Console.WriteLine(finder.FindPath(new PathPoint(0, 0), new PathPoint(0, 2)).Status);   // GoalBlocked
Console.WriteLine(finder.FindPath(new PathPoint(0, 2), new PathPoint(0, 0)).Status);   // StartBlocked
Console.WriteLine(finder.FindPath(new PathPoint(0, 0), new PathPoint(50, 50)).Status); // Invalid
```

A `Pathfinder` handles one query at a time and is not thread-safe. Dispose it when you are done. For parallel queries use a [pool](#many-queries-in-parallel).

## Options and smoothing

`Pathfinder.Options` is a `PathfinderOptions`.

- `Smooth` (default `true`) removes waypoints that a straight walk can skip. Smoothing never changes `Cost`. It only replaces stretches over normal ground, so terrain costs are never skipped.
- `MaxExpansions` (default `null`, no limit) stops a query after that many expanded tiles with `LimitReached`. No partial route is returned. Use it to bound the cost of queries to far or unreachable goals. Values below 1 throw. For `HpaStar` it counts cluster entrances, not tiles inside a cluster.

```csharp
finder.Options.Smooth = false;
PathResult raw = finder.FindPath(new PathPoint(0, 0), new PathPoint(0, 4));
Console.WriteLine($"{raw.Steps} {raw.Cost}");
// 19 196
```

The same route has 19 points unsmoothed and 5 smoothed, at the same cost. `PathSmoother.Smooth(map, points)` does the same to a route you already have.

```csharp
PathMap big = new(200, 200);
big.SetBlocked(100, 0, 1, 199);

using Pathfinder limited = new(big);
limited.Options.MaxExpansions = 50;
Console.WriteLine(limited.FindPath(new PathPoint(0, 0), new PathPoint(199, 0)).Status);
// LimitReached
```

The later examples reuse `big`, a 200 by 200 map with a wall at x = 100 from y = 0 to y = 198.

## Terrain costs

`SetExtraCost` adds a cost for entering a tile, for mud, forest or a busy road. A value of 5 makes a tile half again as expensive as normal ground. The limit is `PathMap.MAX_EXTRA_COST` (10 000); larger values throw `ArgumentOutOfRangeException`. For a tile nobody can cross, use `SetBlocked`.

```csharp
PathMap open = new(5, 3);
using Pathfinder costed = new(open);
Console.WriteLine(costed.FindPath(new PathPoint(0, 1), new PathPoint(4, 1)).Cost);
// 40
for (int y = 0; y < 3; y++) open.SetExtraCost(2, y, 50);
PathResult muddy = costed.FindPath(new PathPoint(0, 1), new PathPoint(4, 1));
Console.WriteLine($"{muddy.Cost} {open.HasTerrainCosts}");
// 90 True
```

Only the default algorithm supports terrain costs. Creating a `Pathfinder` with any other algorithm on a map that has costed tiles throws `InvalidOperationException`:

```
JumpPointSearch needs uniform terrain, but the map has tiles with extra cost. Use Default, or remove the costs.
```

`CrowdField` ignores extra costs. `TryFindPathToNearest` uses the default engine, so it respects them.

## Choosing an algorithm

Pass a `PathfinderAlgorithm` to the constructor. All of them find a route of the same cost on the same map (the example below shows five equal costs). They differ in speed and in what they support.

| Algorithm | Terrain costs | Stacked maps | Sees map edits | Pick it for |
| --- | --- | --- | --- | --- |
| `Default` | yes | yes | yes | Almost everything. Start here. |
| `BitboardAStar` | no | yes | no | Cluttered or stacked maps that do not change. |
| `JumpPointSearch` | no | no | yes | Open maps with scattered obstacles. |
| `JpsPlus` | no | no | no | Large, static, open maps queried often. |
| `HpaStar` | no | yes | no | Very large static maps. |

"Sees map edits" means the next query reflects changes made after the pathfinder was created. `BitboardAStar`, `JpsPlus` and `HpaStar` precompute data in the constructor, so rebuild the pathfinder after changing the map. `JumpPointSearch` and `JpsPlus` throw `InvalidOperationException` for stacked maps.

```csharp
foreach (PathfinderAlgorithm a in Enum.GetValues<PathfinderAlgorithm>())
{
    using Pathfinder fa = new(big, a);
    PathResult r = fa.FindPath(new PathPoint(0, 0), new PathPoint(199, 0));
    Console.WriteLine($"{a}: {r.Status} cost {r.Cost}");
}
// Default: Found cost 4776
// BitboardAStar: Found cost 4776
// JumpPointSearch: Found cost 4776
// JpsPlus: Found cost 4776
// HpaStar: Found cost 4776
```

## Nearest of several targets

`TryFindPathToNearest` finds the cheapest route to any of several goals, such as the closest of a few exits. Blocked or out-of-bounds targets are skipped. `Goal` and the last point of the route name the target that won. When every target is unusable the status is `Invalid`.

```csharp
PathMap town = new(10, 10);
using Pathfinder nearestFinder = new(town);
nearestFinder.TryFindPathToNearest(
    new PathPoint(0, 0),
    [new PathPoint(9, 9), new PathPoint(3, 0), new PathPoint(0, 8)],
    out PathResult nearest);
Console.WriteLine($"{nearest.Goal} {nearest.Cost}");
// PathPoint { X = 3, Y = 0, Layer = 0 } 30
```

## Stepping through a search

`BeginSearch` returns a `PathSearch` that you advance a bounded number of expansions at a time, so one long query does not block a frame or a request. `Step` returns `null` while running, then the final `PathStatus`. `GetResult` throws while the search is still running.

```csharp
using Pathfinder stepper = new(big);
PathSearch search = stepper.BeginSearch(new PathPoint(0, 0), new PathPoint(199, 0));
int calls = 0;
while (search.Step(maxNodes: 2000) is null) { calls++; }
PathResult stepped = search.GetResult();
Console.WriteLine($"{calls} {stepped.Found} {stepped.Cost} {search.NodesExpanded}");
// 10 True 4776 20133
```

One pathfinder runs one search at a time. Starting another query on the same instance abandons the stepped search, and its next `Step` or `GetResult` throws `InvalidOperationException`. Only the default algorithm advances in steps; the others finish on the first `Step`.

## Several floors

`PathMapStack` joins same-sized maps into layers. `AddLayer` copies the map and returns the layer index. `ConnectStairs(x, y, lowerLayer)` links a tile with the tile directly above it, and routes can change layer only there. Both tiles must be walkable. Add all layers and stairs before creating a `Pathfinder`.

```csharp
PathMap ground = PathMap.FromRows(["....", "....", "...."]);
PathMap cellar = PathMap.FromRows(["....", ".##.", "...."]);
PathMapStack stack = new();
Console.WriteLine(stack.AddLayer(ground) + " " + stack.AddLayer(cellar));
// 0 1
stack.ConnectStairs(3, 1, lowerLayer: 0);

using Pathfinder multi = new(stack);
PathResult up = multi.FindPath(new PathPoint(0, 1, 0), new PathPoint(0, 1, 1));
Console.WriteLine($"{up.Cost} {string.Join(" ", up.Points.Select(p => $"({p.X},{p.Y},{p.Layer})"))}");
// 78 (0,1,0) (3,1,0) (3,1,1) (2,0,1) (1,0,1) (0,1,1)
```

A layer change costs 10. Edit tiles through the stack (`SetBlocked(x, y, layer)`, `SetExtraCost(x, y, layer, cost)`), not the original maps, because layers are copies. A stair stays a stair if its tile is blocked and unblocked again. A layer of a different size throws `ArgumentException`.

## Many queries in parallel

`PathfinderPool` runs `FindPathAsync` queries on worker threads, each with its own `Pathfinder`. Idle workers are reused, so the setup cost of an algorithm such as JPS+ is paid at most once per concurrent query. `maxConcurrency` of 0 or less means one per processor. Extra queries wait for a free slot.

```csharp
using PathfinderPool pool = new(big, maxConcurrency: 4);
PathResult[] results = await Task.WhenAll(
    Enumerable.Range(0, 8).Select(i =>
        pool.FindPathAsync(new PathPoint(0, i), new PathPoint(199, i))));
Console.WriteLine(string.Join(",", results.Select(r => r.Cost)));
// 4776,4756,4736,4716,4696,4676,4656,4636
```

Cancelling the token only stops a query that has not started. A running search finishes first. Disposing the pool makes waiting queries throw `ObjectDisposedException`. The pool uses default options (smoothing on). Do not edit the map while queries run.

## Many agents, one goal

`CrowdField` does one sweep of the map from a goal, then every agent looks up its next step with no search. Use it when many agents head for the same place. `SetGoal` rebuilds the field, and also picks up any map edits made since the last build. Until then the field is a snapshot.

```csharp
PathMap room = new(8, 8);
room.SetBlocked(4, 0, 1, 6);
using CrowdField field = new(room);
field.SetGoal(new PathPoint(7, 0));
Console.WriteLine(field.DistanceAt(new PathPoint(0, 0)));
// 148

PathPoint pos = new(0, 0);
int moves = 0;
while (field.TryGetNextStep(pos, out PathPoint next)) { pos = next; moves++; }
Console.WriteLine($"{pos} {moves}");
// PathPoint { X = 7, Y = 0, Layer = 0 } 12

field.TryFindPath(new PathPoint(0, 0), out PathResult fieldRoute);
Console.WriteLine($"{fieldRoute.Cost} {fieldRoute.NodesExpanded}");
// 148 0
```

- `DistanceAt` returns -1 for tiles that cannot reach the goal.
- `TryGetNextStep` returns false at the goal or on an unreachable tile.
- `SetGoal` throws `ArgumentOutOfRangeException` for a goal outside the map and `ArgumentException` for a blocked one. Using the field before `SetGoal` throws `InvalidOperationException`.
- Distances ignore extra terrain costs.
- It works on a `PathMapStack` too.
