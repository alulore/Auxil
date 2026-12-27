namespace Auxil.Grids;

/// <summary>Makes a <see cref="Grid{T}" /> from rows of text, such as a map drawn in a file.</summary>
[PublicAPI]
public static class Grid
{
	/// <summary>Creates a grid with one character per tile. The first row is the top one.</summary>
	/// <param name="rows">The rows, all of the same length.</param>
	public static Grid<char> FromRows(params IEnumerable<string> rows) =>
		FromRows(rows, tile => tile);

	/// <summary>Creates a grid from text, turning each character into what the tile holds. The first row is the top one.</summary>
	/// <param name="rows">The rows, all of the same length.</param>
	/// <param name="read">What a character stands for.</param>
	/// <typeparam name="T">What a tile holds.</typeparam>
	public static Grid<T> FromRows<T>(IEnumerable<string> rows, Func<char, T> read)
	{
		ArgumentNullException.ThrowIfNull(rows);
		ArgumentNullException.ThrowIfNull(read);

		string[] lines = [.. rows];

		if (lines.Length == 0 || lines[0].Length == 0)
		{
			throw new ArgumentException("A grid needs at least one tile.", nameof(rows));
		}

		int wrong = Array.FindIndex(lines, line => line.Length != lines[0].Length);

		return wrong < 0
			? new Grid<T>(lines[0].Length, lines.Length, point => read(lines[point.Y][point.X]))
			: throw new ArgumentException(
				$"Row {wrong} is {lines[wrong].Length} long, but the first row is {lines[0].Length} long.",
				nameof(rows)
			);
	}
}
