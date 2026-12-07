namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with characters.</summary>
[PublicAPI]
public static class CharExtensions
{
	/// <param name="c">The character to repeat.</param>
	extension(char c)
	{
		/// <summary>Whether the character is a lowercase letter.</summary>
		public bool IsLower() => char.IsLower(c);

		/// <summary>Whether the character is an uppercase letter.</summary>
		public bool IsUpper() => char.IsUpper(c);

		/// <summary>Whether the character is a decimal digit.</summary>
		public bool IsDigit() => char.IsDigit(c);

		/// <summary>Whether the character is a control character.</summary>
		public bool IsControlChar() => char.IsControl(c);

		/// <summary>Whether the character is white space.</summary>
		public bool IsWhiteSpace() => char.IsWhiteSpace(c);

		/// <summary>Whether the character is a letter.</summary>
		public bool IsLetter() => char.IsLetter(c);

		/// <summary>Whether the character is a letter or a decimal digit.</summary>
		public bool IsLetterOrDigit() => char.IsLetterOrDigit(c);

		/// <summary>Returns the lowercase invariant form of the character.</summary>
		public char ToLowerInvariant() => char.ToLowerInvariant(c);

		/// <summary>Returns the uppercase invariant form of the character.</summary>
		public char ToUpperInvariant() => char.ToUpperInvariant(c);

		/// <summary>Returns a string containing the character repeated the given number of times.</summary>
		/// <param name="count">The number of repetitions; values below one produce an empty string.</param>
		public string Repeat(int count) => count <= 0 ? string.Empty : new string(c, count);
	}
}
