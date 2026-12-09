namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with characters.</summary>
[PublicAPI]
public static class CharExtensions
{
	/// <param name="c">The character to repeat.</param>
	extension(char c)
	{
		/// <summary>Returns a string containing the character repeated the given number of times.</summary>
		/// <param name="count">The number of repetitions; values below one produce an empty string.</param>
		public string Repeat(int count) => count <= 0 ? string.Empty : new string(c, count);
	}
}
