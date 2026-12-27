# Grids

`Grid<T>` is a rectangle of tiles that each hold something of yours: a character, an enum, an id, a class. Use it for a map, a board, or the slots of a bag. It lives in `Auxil.Grids`, and points are `PathPoint` from `Auxil.Pathfinding`, so results go straight into the pathfinder.

Tiles are addressed as (X, Y) from (0, 0) at the top left, with Y growing downwards.

## Make one

```csharp
using Auxil.Grids;
using Auxil.Pathfinding;

Grid<int> empty = new(10, 8, fill: 0);                    // the same on every tile
Grid<int> made = new(10, 8, point => point.X + point.Y);  // asked for each tile

Grid<char> map = Grid.FromRows(
    "......",
    "..#...",
    "......");

map[5, 0] = '~';
char tile = map[new PathPoint(2, 1)];   // '#'
```

`Grid.FromRows(rows, read)` turns each character into your own type. Rows of different lengths are an error that names the row. Reading or changing a tile outside the grid throws; ask `Contains` first when you are not sure.

## Ask it things

You say what a tile means each time you ask, so the same map can answer "what blocks sight" and "what blocks walking" differently.

```csharp
PathPoint guard = new(1, 1);
PathPoint thief = new(4, 1);

map.CanSee(guard, thief, blocks: tile => tile == '#');           // false, the wall is between them
map.VisibleFrom(guard, radius: 5, blocks: tile => tile == '#');  // every tile the guard sees
map.Circle(guard, radius: 1);                                    // 5 tiles: a plus shape
map.Line(guard, new PathPoint(4, 2));                            // the tiles of a straight line
map.Neighbours(guard, diagonals: true);                          // the 8 tiles around it
map.FloodFill(guard, belongs: tile => tile == '.');              // the whole open area it stands in
```

| Method | Good to know |
| --- | --- |
| `CanSee`, `VisibleFrom` | The two ends never block, so you can see a wall itself. Sight works both ways: if A sees B, then B sees A. A line exactly through a corner is blocked only when both tiles beside the corner block. |
| `Circle` | Every tile whose centre is within the radius. 0 is one tile, 1 a plus shape, 1.5 a square of 3 by 3. Tiles outside the grid are left out. |
| `Line` | The line back has the same tiles in the other order. |
| `FloodFill` | The start comes first and the nearest tiles next. It is empty when the start does not belong. |

## Does it fit?

```csharp
Grid<string?> bag = new(6, 4, fill: null);

if (bag.Fits(new PathPoint(0, 0), width: 1, height: 3, free: slot => slot is null))
{
    // Room for a sword of 1 by 3 slots.
}
```

A rectangle that sticks out of the grid does not fit.

## Find paths on it

```csharp
PathMap walls = map.ToPathMap(
    blocked: tile => tile == '#',
    extraCost: tile => tile == '~' ? 50 : 0);

using Pathfinder finder = new(walls);
```

The path map is a copy. When a tile changes, change it there too with `SetBlocked`, which is much faster than making a new one. See [pathfinding](pathfinding.md).

## Save it

`ToState()` gives a plain record with the width, the height and every tile, and `Grid<T>.FromState(state)` restores it.
