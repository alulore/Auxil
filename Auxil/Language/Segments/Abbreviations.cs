using System.Collections.Frozen;

namespace Auxil.Language.Segments;

/// <summary>
/// The CLDR sentence break suppressions of a language: abbreviations such as "Mr." or "z.B." after which a
/// sentence does not end. The match is on the letters and dots before the break, case-sensitive as CLDR lists
/// them, and must start a word, so the entry "O." does not match "Hello.".
/// </summary>
internal sealed class Abbreviations
{
	private readonly FrozenSet<string> _entries;
	private readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>> _lookup;

	/// <summary>Creates the set.</summary>
	/// <param name="entries">The abbreviations, as CLDR lists them.</param>
	internal Abbreviations(string[] entries)
	{
		_entries = entries.ToFrozenSet(StringComparer.Ordinal);
		_lookup = _entries.GetAlternateLookup<ReadOnlySpan<char>>();
	}

	/// <summary>Whether the text before a break ends with a listed abbreviation, so the break is suppressed.</summary>
	/// <param name="text">The whole text.</param>
	/// <param name="boundary">The index of the break. A line break right before it keeps the break.</param>
	internal bool EndsBefore(ReadOnlySpan<char> text, int boundary)
	{
		int end = boundary;

		while (end > 0 && char.IsWhiteSpace(text[end - 1]))
		{
			if (IsLineBreak(text[end - 1]))
			{
				return false;
			}

			end--;
		}

		int start = end;

		while (start > 0 && (char.IsLetter(text[start - 1]) || text[start - 1] == '.'))
		{
			start--;
		}

		while (start < end && text[start] == '.')
		{
			start++;
		}

		return _entries.Count > 0 && end > start && _lookup.Contains(text[start..end]);
	}

	private static bool IsLineBreak(char value) =>
		value is '\n' or '\r' or '\u0085' or '\x2028' or '\x2029';
}
