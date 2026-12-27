namespace Auxil.Grids;

/// <summary>A saved <see cref="Grid{T}" />.</summary>
/// <param name="Width">Number of tiles horizontally.</param>
/// <param name="Height">Number of tiles vertically.</param>
/// <param name="Tiles">What every tile holds, row by row from the top left.</param>
/// <typeparam name="T">What a tile holds.</typeparam>
[PublicAPI]
public sealed record GridState<T>(int Width, int Height, IReadOnlyList<T> Tiles);
