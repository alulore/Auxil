using System.Numerics;

namespace Auxil.Procedural;

/// <summary>What <see cref="Cells.At(double, double)" /> found at one position.</summary>
/// <param name="Id">
/// A stable hash of the owning cell, the same for every position nearest to that feature point.
/// Use it to pick a biome, a colour or a name per region.
/// </param>
/// <param name="Point">The feature point that owns the position.</param>
/// <param name="Distance">The distance to the nearest feature point.</param>
/// <param name="SecondDistance">
/// The distance to the second nearest feature point. <c>SecondDistance - Distance</c> is near zero
/// on region borders, which gives cracks and edges.
/// </param>
[PublicAPI]
public readonly record struct CellHit(
	ulong Id,
	Vector2 Point,
	double Distance,
	double SecondDistance
);
