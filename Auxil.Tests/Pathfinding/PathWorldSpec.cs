using System.Collections.Concurrent;
using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// A world described as plain data, independent of the library: blocked tiles, extra costs and
/// stairs. Tests build the real <see cref="PathMap"/> or <see cref="PathMapStack"/> from it and
/// run the reference search on the spec itself.
/// </summary>
public sealed class PathWorldSpec
{
	public PathWorldSpec(int width, int height, int layers)
	{
		Width = width;
		Height = height;
		Layers = layers;
		Blocked = new bool[width * height * layers];
		Extra = new int[width * height * layers];
		LinkedUp = new bool[width * height * layers];
	}

	public int Width { get; }

	public int Height { get; }

	public int Layers { get; }

	public bool[] Blocked { get; }

	public int[] Extra { get; }

	/// <summary>True for a tile that has a stair up to the tile directly above it.</summary>
	public bool[] LinkedUp { get; }

	public int Size => Blocked.Length;

	/// <summary>Searches already run on this world, by source tile; see <see cref="PathOracle.SharedDistances"/>.</summary>
	internal ConcurrentDictionary<int, Lazy<int[]>> Remembered { get; } = new();

	public bool HasExtraCosts => Extra.Any(cost => cost != 0);

	public int Index(PathPoint point) => (point.Layer * Height + point.Y) * Width + point.X;

	public PathPoint PointOf(int index) =>
		new(index % Width, index / Width % Height, index / (Width * Height));

	public bool Contains(int x, int y, int layer) =>
		x >= 0 && y >= 0 && layer >= 0 && x < Width && y < Height && layer < Layers;

	public bool IsWalkable(PathPoint point) =>
		Contains(point.X, point.Y, point.Layer) && !Blocked[Index(point)];

	public void Block(int x, int y, int layer = 0) =>
		Blocked[Index(new PathPoint(x, y, layer))] = true;

	public void AddStair(int x, int y, int lowerLayer) =>
		LinkedUp[Index(new PathPoint(x, y, lowerLayer))] = true;

	/// <summary>True when one step from one tile to the next is legal under the movement rules.</summary>
	public bool IsLegalStep(PathPoint from, PathPoint to)
	{
		if (!IsWalkable(from) || !IsWalkable(to))
		{
			return false;
		}

		int dx = to.X - from.X;
		int dy = to.Y - from.Y;
		int dz = to.Layer - from.Layer;
		if (dz != 0)
		{
			return dx == 0 && dy == 0 && Math.Abs(dz) == 1 && LinkedUp[Index(dz > 0 ? from : to)];
		}

		if (Math.Abs(dx) > 1 || Math.Abs(dy) > 1 || (dx == 0 && dy == 0))
		{
			return false;
		}

		bool diagonal = dx != 0 && dy != 0;
		return !diagonal
			|| IsWalkable(new PathPoint(from.X + dx, from.Y, from.Layer))
			|| IsWalkable(new PathPoint(from.X, from.Y + dy, from.Layer));
	}

	/// <summary>Cost of the legal step: 10 straight or vertical, 14 diagonal, plus the target's extra cost.</summary>
	public int StepCost(PathPoint from, PathPoint to) =>
		(from.X != to.X && from.Y != to.Y ? 14 : 10) + Extra[Index(to)];

	/// <summary>A copy of this world with one more blocked tile.</summary>
	public PathWorldSpec WithBlocked(PathPoint tile)
	{
		PathWorldSpec copy = new(Width, Height, Layers);
		Array.Copy(Blocked, copy.Blocked, Size);
		Array.Copy(Extra, copy.Extra, Size);
		Array.Copy(LinkedUp, copy.LinkedUp, Size);
		copy.Blocked[Index(tile)] = true;
		return copy;
	}

	/// <summary>Builds the real map; only valid for one layer.</summary>
	public PathMap BuildMap()
	{
		PathMap map = new(Width, Height);
		for (int index = 0; index < Size; index++)
		{
			PathPoint point = PointOf(index);
			map.SetBlocked(point.X, point.Y, Blocked[index]);
			if (Extra[index] > 0)
			{
				map.SetExtraCost(point.X, point.Y, Extra[index]);
			}
		}

		return map;
	}

	/// <summary>Builds the real stack: layers first, then costs, then stairs, then blocks (stairs need open tiles).</summary>
	public PathMapStack BuildStack()
	{
		PathMapStack stack = new();
		for (int layer = 0; layer < Layers; layer++)
		{
			stack.AddLayer(new PathMap(Width, Height));
		}

		for (int index = 0; index < Size; index++)
		{
			PathPoint point = PointOf(index);
			if (Extra[index] > 0)
			{
				stack.SetExtraCost(point, Extra[index]);
			}
		}

		for (int index = 0; index < Size; index++)
		{
			PathPoint point = PointOf(index);
			if (LinkedUp[index])
			{
				stack.ConnectStairs(point.X, point.Y, point.Layer);
			}
		}

		for (int index = 0; index < Size; index++)
		{
			PathPoint point = PointOf(index);
			if (Blocked[index])
			{
				stack.SetBlocked(point, true);
			}
		}

		return stack;
	}

	public Pathfinder BuildFinder(PathfinderAlgorithm algorithm) =>
		Layers == 1
			? new Pathfinder(BuildMap(), algorithm)
			: new Pathfinder(BuildStack(), algorithm);

	public CrowdField BuildCrowdField() =>
		Layers == 1 ? new CrowdField(BuildMap()) : new CrowdField(BuildStack());
}
