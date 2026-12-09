using System.Collections.Frozen;

namespace Auxil.Language.Segments;

/// <summary>
/// The CLDR sentence break suppressions of a language: abbreviations such as "Mr." or "z.B." after which a
/// sentence does not end. The match is on the letters and dots before the break, case-sensitive as CLDR lists
/// them, and must start a word, so the entry "O." does not match "Hello.". <see cref="IgnoringCase" /> adds
/// case-insensitive matching for capitalization.
/// </summary>
internal sealed class Abbreviations
{
	private readonly string[] _source;
	private readonly FrozenSet<string> _entries;
	private readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>> _lookup;
	private readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>>? _foldedLookup;

	/// <summary>Creates the set.</summary>
	/// <param name="entries">The abbreviations, as CLDR lists them.</param>
	internal Abbreviations(string[] entries)
		: this(entries, [], false) { }

	private Abbreviations(string[] entries, string[] folded, bool useFolded)
	{
		_source = entries;
		_entries = entries.ToFrozenSet(StringComparer.Ordinal);
		_lookup = _entries.GetAlternateLookup<ReadOnlySpan<char>>();

		if (useFolded)
		{
			_foldedLookup = folded
				.ToFrozenSet(StringComparer.OrdinalIgnoreCase)
				.GetAlternateLookup<ReadOnlySpan<char>>();
		}
	}

	/// <summary>
	/// The same abbreviations, also matched without regard to case, for deciding whether a lower-case "mr."
	/// ends a sentence when capitalizing. An exact match of any entry still counts ("Col. sanders"); on top of
	/// that, an entry with capitals matches in any case, except a single letter ("A.") because a lower-case
	/// letter and a dot is more likely the end of a sentence than an initial, and any entry whose lower-case
	/// form is an ordinary word ("Rep.", "Min."): "he is a rep. then" must still start a sentence.
	/// </summary>
	/// <param name="ordinaryWords">Lower-case words, without the dot, that are not treated as abbreviations when they are lower case.</param>
	internal Abbreviations IgnoringCase(IReadOnlySet<string> ordinaryWords) =>
		new(
			_source,
			[
				.. _source.Where(entry =>
					entry.Count(char.IsLetter) > 1
					&& !ordinaryWords.Contains(entry.TrimEnd('.').ToLowerInvariant())
				),
			],
			true
		);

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

		if (_entries.Count == 0 || end <= start)
		{
			return false;
		}

		ReadOnlySpan<char> candidate = text[start..end];
		return _lookup.Contains(candidate) || (_foldedLookup?.Contains(candidate) ?? false);
	}

	private static bool IsLineBreak(char value) =>
		value is '\n' or '\r' or '\u0085' or '\x2028' or '\x2029';
}
