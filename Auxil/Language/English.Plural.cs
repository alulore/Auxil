using System.Diagnostics.CodeAnalysis;
using Auxil.Language.Generated;

namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>
	/// The plural of an English noun or noun phrase, keeping the capitalization of the input
	/// ("Wolf" is "Wolves", "WOLF" is "WOLVES", "Child" is "Children"). Leading and trailing white space is removed.
	/// <list type="bullet">
	/// <item>Irregular and unchanged nouns come from the word lists: child to children, man to men, person to
	/// people, mouse to mice, goose to geese, tooth to teeth, foot to feet, ox to oxen, die to dice, cactus to
	/// cacti, crisis to crises, phenomenon to phenomena, criterion to criteria; fish, sheep, deer, moose, series,
	/// species, aircraft, salmon, trout and news stay as they are. Solid compounds follow their last part:
	/// policewoman to policewomen, midwife to midwives.</item>
	/// <item>Listed nouns in f or fe take ves (wolf, knife, life, leaf, half, shelf, thief, loaf, wife, elf, calf);
	/// roof, chief, belief, chef, cliff and proof are regular.</item>
	/// <item>Listed nouns in o take oes (potato, tomato, hero, echo, veto); every other noun in o takes s (photo,
	/// piano, radio, zoo, video).</item>
	/// <item>A consonant and y becomes ies (city), a vowel and y takes s (key); s, x, z, ch and sh take es (bus to
	/// buses, quiz to quizzes). Everything else takes s.</item>
	/// <item>A compound noun pluralises its head where that is listed (mother-in-law to mothers-in-law, passer-by to
	/// passers-by, cup of tea to cups of tea) and otherwise its last word (fishing boat to fishing boats).</item>
	/// <item>An all-caps word of two to five letters is an acronym, so shouted ordinary words are read as acronyms
	/// too: UFO is UFOs, CD is CDs, NPC is NPCs, and BOSS is BOSSes (es after S, X, Z, SH and CH, lower case); WOLF is
	/// WOLFs. To shout a plural, pluralise first and then upper-case it. A longer all-caps word gets an all-caps
	/// ending: MONSTER is MONSTERS.</item>
	/// </list>
	/// </summary>
	/// <param name="noun">The singular noun or noun phrase.</param>
	/// <exception cref="ArgumentException">The noun is empty or white space.</exception>
	public string Plural(string noun)
	{
		string text = EnglishText.Require(noun, nameof(noun));
		(int start, int end) = HeadWord(text);

		if (end <= start)
		{
			return text;
		}

		string plural = PluralOfWord(text[start..end]);
		return string.Concat(text.AsSpan(0, start), plural, text.AsSpan(end));
	}

	/// <summary>
	/// The noun for a count: the singular for one (by the CLDR plural category, so -1 is singular too) and the plural
	/// for everything else, zero included: "wolf", "wolves".
	/// </summary>
	/// <param name="count">The count.</param>
	/// <param name="noun">The singular noun or noun phrase.</param>
	/// <exception cref="ArgumentException">The noun is empty or white space.</exception>
	public string PluralFor(long count, string noun)
	{
		string text = EnglishText.Require(noun, nameof(noun));
		return PluralOf(count) == PluralCategory.One ? text : Plural(text);
	}

	private static (int Start, int End) HeadWord(string text)
	{
		(int Start, int End)? listed = ListedHead(text);

		if (listed is not null)
		{
			return listed.Value;
		}

		int end = text.Length;

		while (end > 0 && !EnglishText.IsWordCharacter(text[end - 1]))
		{
			end--;
		}

		return (WordStart(text, end), end);
	}

	private static int WordStart(string text, int end)
	{
		int start = EnglishText.LastWordStart(text[..end]);

		while (start < end && !EnglishText.IsWordCharacter(text[start]))
		{
			start++;
		}

		return start;
	}

	private static (int Start, int End)? ListedHead(string text)
	{
		(int Index, string Entry)? best = null;

		foreach (string entry in EnglishWords.HeadFirstCompounds)
		{
			int found = FindCompound(text, entry);

			if (found >= 0 && (best is null || found < best.Value.Index))
			{
				best = (found, entry);
			}
		}

		if (best is null)
		{
			return null;
		}

		(int index, string entryText) = best.Value;

		if (entryText[0] is ' ' or '-')
		{
			int start = WordStart(text, index);
			return index > start ? (start, index) : null;
		}

		return (index, index + entryText.AsSpan().IndexOfAny(' ', '-'));
	}

	private static int FindCompound(string text, string entry)
	{
		int from = 0;

		while (from < text.Length)
		{
			int index = text.IndexOf(entry, from, StringComparison.OrdinalIgnoreCase);

			if (index < 0)
			{
				return -1;
			}

			bool startsAtWord =
				entry[0] is ' ' or '-'
				|| index == 0
				|| !EnglishText.IsWordCharacter(text[index - 1]);
			int after = index + entry.Length;
			bool endsAtWord =
				entry[^1] is ' ' or '-'
				|| after == text.Length
				|| !EnglishText.IsWordCharacter(text[after]);

			if (startsAtWord && endsAtWord)
			{
				return index;
			}

			from = index + 1;
		}

		return -1;
	}

	private string PluralOfWord(string word)
	{
		if (EnglishText.IsAcronym(word))
		{
			return word + (word is [.., 'S' or 'X' or 'Z'] or [.., 'S' or 'C', 'H'] ? "es" : "s");
		}

		string lower = Culture.TextInfo.ToLower(word);
		return EnglishText.MatchCase(word, lower, PluralOfLower(lower));
	}

	private static string PluralOfLower(string lower)
	{
		if (EnglishWords.UnchangedPlurals.Contains(lower))
		{
			return lower;
		}

		if (TryKnownPlural(lower, out string? known))
		{
			return known;
		}

		if (TryCompoundPlural(lower, out string? compound))
		{
			return compound;
		}

		return RegularPlural(lower);
	}

	private static bool TryKnownPlural(string lower, [NotNullWhen(true)] out string? plural)
	{
		if (EnglishWords.IrregularPlurals.TryGetValue(lower, out plural))
		{
			return true;
		}

		if (EnglishWords.VesPlurals.Contains(lower))
		{
			plural = string.Concat(
				lower.AsSpan(
					0,
					lower.EndsWith("fe", StringComparison.Ordinal)
						? lower.Length - 2
						: lower.Length - 1
				),
				"ves"
			);
			return true;
		}

		plural = null;
		return false;
	}

	private static bool TryCompoundPlural(string lower, [NotNullWhen(true)] out string? plural)
	{
		plural = null;

		if (EnglishWords.NotCompounds.Contains(lower))
		{
			return false;
		}

		foreach (string suffix in EnglishWords.CompoundSuffixes)
		{
			if (
				lower.Length > suffix.Length
				&& lower.EndsWith(suffix, StringComparison.Ordinal)
				&& TryKnownPlural(suffix, out string? ending)
			)
			{
				plural = string.Concat(lower.AsSpan(0, lower.Length - suffix.Length), ending);
				return true;
			}
		}

		return false;
	}

	private static string RegularPlural(string lower)
	{
		if (EnglishWords.PlainSPlurals.Contains(lower))
		{
			return lower + "s";
		}

		if (EnglishText.EndsInSibilant(lower))
		{
			return lower + "es";
		}

		if (lower is [.., 'o'])
		{
			return lower + (EnglishWords.OesPlurals.Contains(lower) ? "es" : "s");
		}

		return EnglishText.EndsInConsonantAnd(lower, 'y')
			? string.Concat(lower.AsSpan(0, lower.Length - 1), "ies")
			: lower + "s";
	}
}
