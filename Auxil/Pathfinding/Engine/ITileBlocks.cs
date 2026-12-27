namespace Auxil.Pathfinding.Engine;

/// <summary>Says which tiles stop a straight line. A struct, so the check costs no call through an interface.</summary>
internal interface ITileBlocks
{
	bool IsBlocked(int x, int y);
}
