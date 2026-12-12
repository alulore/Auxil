# Procedural

`Auxil.Procedural` generates repeatable terrain-like data: gradient noise (`Noise`), Voronoi regions (`Cells`) and evenly spaced random points (`Scatter`). All of it is driven by a [`Seed`](randomness.md), and the same seed and coordinates give the same values on every platform. Reach for it for maps, textures, heightfields, region layouts and placement of items that should look natural.

Treat the output as saved data. A seed that rebuilds a world today will rebuild it identically later.

## Noise

`Noise` is smooth gradient noise with values from -1 to 1. 1D is gradient noise, 2D and 3D are simplex noise. `Frequency` sets how many features fit in one unit, so a lower value gives larger shapes. Sampling does not allocate, and a `Noise` is immutable and thread-safe. Set the other settings with an object initialiser.

```csharp
using Auxil.Procedural;
using Auxil.Randomness;

Noise noise = new(Seed.From("terrain"), frequency: 0.02) { Layers = 5 };
double line = noise.At(10.5);                 // 0.24348032773810194, 1D
double flat = noise.At(100.0, 200.0);         // 0.0010547733196976813, 2D
double solid = noise.At(1.0, 2.0, 3.0);       // -0.24341638835484658, 3D
```

There are `float` overloads that compute in `double` and round once.

### Layered noise

`Layered` adds several layers, each finer and fainter than the last, so hills get bumps and the bumps get grit. The result stays in [-1, 1]. Three settings shape it: `Layers` (4 by default), `Lacunarity` (how much finer each layer is, 2 by default) and `Persistence` (how much amplitude each layer keeps, 0.5 by default).

```csharp
double height = noise.Layered(100.0, 200.0);      // -0.14768050626298693
```

This small map uses `Layered` with a threshold. Water is `~`, land is `.` and hills are `^`:

```csharp
Noise small = new(Seed.From("terrain"), 0.15) { Layers = 3 };
for (int y = 0; y < 6; y++)
{
    for (int x = 0; x < 24; x++)
    {
        double h = small.Layered(x, y);
        Console.Write(h < -0.2 ? '~' : h < 0.2 ? '.' : '^');
    }
    Console.WriteLine();
}
// ...^^..~~~...^^^^^.^.~.^
// ^^^^^..~~~.^^...^.^^^.~~
// ^^..^^.~~.^^.~~~~.^^..~~
// .^..^^^.~.^^.~~~~..^..~~
// ..~~.^^..^^^^~~~~~^^^.~~
// ^.~~~.^..^^^^.~~~~..^...
```

### Other shapes

```csharp
double ridges = noise.Ridged(100.0, 200.0);         // 0.6321316180155641, from 0 to 1, sharp crests
double clouds = noise.Turbulence(100.0, 200.0);     // 0.23103646251340682, from 0 to 1, billowy
double bent = noise.Warped(100.0, 200.0);           // -0.16316303576213492, swirled by a second noise
```

`Warped` shifts each sample point by up to `WarpStrength` (1 by default, 0 turns the warp off) before sampling.

### Looping and tiling

`Loop(t, period)` is 1D noise that repeats exactly every `period`, for looping animation or a ring. `Tiled(x, y, width, height)` is 2D noise that tiles seamlessly, for textures. Both round the period or size to a whole number of lattice cells, so the feature size is as close to `Frequency` as the loop allows.

```csharp
double start = noise.Loop(0.0, 100.0);          // 0
double end = noise.Loop(100.0, 100.0);          // 0
float a = noise.Tiled(10f, 20f, 256f, 256f);    // 0.41715372
float b = noise.Tiled(266f, 276f, 256f, 256f);  // 0.41715372, one tile further on
```

### Filling a grid

`Fill` writes a whole chunk of 2D noise into a span without allocating, row by row. Each cell equals the matching single lookup exactly. `FillLayered` does the same with `Layered`.

```csharp
float[] grid = new float[4 * 3];
noise.Fill(grid, 4, 3, 0, 0, 1);        // width, height, startX, startY, step
// 0.000 0.047 0.094 0.138
// 0.114 0.161 0.206 0.248
// 0.226 0.272 0.315 0.356
bool same = grid[5] == noise.At(1f, 1f);     // true
```

`Frequency`, `Lacunarity` and `Persistence` must be finite and above 0, and `Layers` must be at least 1.

## Cells

`Cells` is Voronoi (Worley) noise. Space is split into regions, each owned by one scattered feature point. Use it for regions, districts, biomes, cracked textures and "which area is this point in". `cellSize` is the width of the grid cell that holds one point. A `Cells` is immutable and thread-safe.

```csharp
Cells regions = new(Seed.From("terrain"), cellSize: 64);
CellHit hit = regions.At(100.0, 40.0);
ulong id = hit.Id;                       // 2805060184587077557
double near = hit.Distance;              // 35.749965080996674
double second = hit.SecondDistance;      // 47.88292775467565
bool sameRegion = regions.At(101.0, 40.0).Id == hit.Id;   // true
```

`CellHit` has the region's stable `Id`, the feature `Point` (a `Vector2`, here `<80.976105, 9.732008>`), the distance to the nearest point and the distance to the second nearest. `SecondDistance - Distance` is close to 0 on region borders, so it gives edges. `Distance` is always exact. `SecondDistance` is exact whenever it is at most one cell size.

The id is a stable hash, so [`StableHash`](randomness.md#stablehash) can turn it into a pick or a short name:

```csharp
string[] biomes = ["forest", "desert", "plains", "marsh"];
string biome = StableHash.Pick(biomes, hit.Id);      // "desert"
string name = StableHash.ToShortId(hit.Id);          // "4vps6r"
```

## Scatter

`Scatter.Points` makes evenly spaced random points over a rectangle from (0, 0) to (width, height), using Poisson disc sampling. No two points are closer than `minDistance`, yet the result looks natural rather than gridded. It takes a `Dice`, which it advances, so the same dice state gives the same points in the same order.

```csharp
IReadOnlyList<Vector2> trees = Scatter.Points(Seed.From("terrain").Dice(), 500, 500, minDistance: 6);
int count = trees.Count;       // 4520
Vector2 first = trees[0];      // <76.23619, 271.65216>
```

The closest pair in that result is 6.0002646 apart. `attempts` (30 by default) is how many candidates are tried around a point before it is given up on. `allowed` is an optional filter for keeping points out of places, such as water or a margin:

```csharp
IReadOnlyList<Vector2> left = Scatter.Points(
    Seed.From("terrain").Dice(), 500, 500, 6, allowed: p => p.X < 250);
int leftCount = left.Count;    // 2303, none beyond x = 250
```

The width, height and minimum distance must be above 0. `Vector2` is `System.Numerics.Vector2`.
