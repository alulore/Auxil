namespace Auxil.Tests.Pathfinding;

/// <summary>The family of random worlds a check draws from.</summary>
public enum WorldKind
{
	/// <summary>One layer, 1 to 25 tiles a side, random walls.</summary>
	Plain,

	/// <summary>One layer like <see cref="Plain"/>, with extra terrain costs on a third of the tiles.</summary>
	Terrain,

	/// <summary>Three small layers joined by stairs.</summary>
	Stacked,

	/// <summary>Two small layers joined by stairs, with terrain costs.</summary>
	StackedTerrain,

	/// <summary>Four small layers joined by stairs, so a stair column can span several floors.</summary>
	Tower,

	/// <summary>One layer of 40 to 140 tiles a side with random walls and wall blocks.</summary>
	Large,

	/// <summary>One layer of 40 to 140 tiles a side carved as a maze with a few walls knocked out.</summary>
	Maze,
}
