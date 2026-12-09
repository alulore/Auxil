using System.Globalization;
using Auxil.Language;

namespace Auxil.Templates;

internal static class GrammarForms
{
	private const double LONG_LIMIT = 9e18;

	internal static bool Blank(string text) => string.IsNullOrWhiteSpace(text);

	internal static bool TryWhole(string text, out long whole)
	{
		whole = 0;

		if (!TryFinite(text, out double number) || number != Math.Floor(number))
		{
			return false;
		}

		if (Math.Abs(number) > LONG_LIMIT)
		{
			return false;
		}

		whole = (long)number;

		return true;
	}

	internal static bool TryFinite(string text, out double number) =>
		double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
		&& double.IsFinite(number);

	internal static string Plural(string value, ReadOnlySpan<string> args)
	{
		if (Blank(value))
		{
			return value;
		}

		return args.Length == 1 && TryWhole(args[0], out long count)
			? Languages.English.PluralFor(count, value)
			: Languages.English.Plural(value);
	}

	internal static string Verb(
		SlotKind kind,
		PronounSet? person,
		string value,
		ReadOnlySpan<string> args
	)
	{
		string word = args[0];

		if (Blank(word) || (kind != SlotKind.Person && value.Length == 0))
		{
			return string.Empty;
		}

		English english = Languages.English;
		EnglishPronouns pronouns = english.Pronouns;

		return kind switch
		{
			SlotKind.Person => person is null ? string.Empty : english.Verb(word, person),
			SlotKind.Number => english.Verb(
				word,
				TryWhole(value, out long count) && count == 1 ? pronouns.It : pronouns.They
			),
			_ => english.Verb(word, pronouns.It),
		};
	}

	internal static string Spell(ILanguage language, string value, SpellStyle style)
	{
		if (!TryWhole(value, out long number))
		{
			return value;
		}

		return style switch
		{
			SpellStyle.Cardinal => language.NumberInWords(number),
			SpellStyle.OrdinalDigits => language.OrdinalNumber(number),
			_ => language.OrdinalInWords(number),
		};
	}

	internal static string Roughly(string value, ReadOnlySpan<string> args)
	{
		if (!TryWhole(value, out long count) || count < 0)
		{
			return value;
		}

		return args.Length == 1 && !Blank(args[0])
			? Languages.English.Roughly(count, args[0])
			: Languages.English.Roughly(count);
	}

	internal static string Counted(string value, ReadOnlySpan<string> args, bool inWords)
	{
		string noun = args[0];

		if (value.Length == 0 || Blank(noun))
		{
			return value;
		}

		English english = Languages.English;

		if (!TryWhole(value, out long count))
		{
			return $"{value} {english.Plural(noun)}";
		}

		return inWords ? english.CountInWords(count, noun) : english.Count(count, noun);
	}

	internal static string Time(string value, bool fromNow)
	{
		if (!TryFinite(value, out double days))
		{
			return value;
		}

		return fromNow ? Languages.English.TimeFromNow(days) : Languages.English.TimeAgo(days);
	}
}
