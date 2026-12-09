using Auxil.Language;

namespace Auxil.Templates;

/// <summary>
/// The noun members of the grammar. A noun that lacks the data its language needs (a French or German gender, a
/// German plural) gives null, which the engine renders as nothing and TemplateCheck reports.
/// </summary>
internal static class NounForms
{
	internal static string? Article(ILanguage language, GrammarContext context, bool definite)
	{
		if (context.Noun is not Noun noun || GrammarForms.Blank(noun.Text))
		{
			return string.Empty;
		}

		return language switch
		{
			English english => definite ? $"the {noun.Text}" : english.WithArticle(noun.Text),
			French french => HasFrenchGender(noun) ? french.WithArticle(noun, definite) : null,
			German german => noun.Gender == Gender.None ? null : german.WithArticle(noun, definite),
			_ => string.Empty,
		};
	}

	internal static string? Plural(
		ILanguage language,
		GrammarContext context,
		ReadOnlySpan<string> args
	)
	{
		if (context.Noun is not Noun noun || GrammarForms.Blank(noun.Text))
		{
			return string.Empty;
		}

		return IsPlural(language, args, 0, true) ? PluralText(language, noun) : noun.Text;
	}

	internal static string? PossessiveOf(
		ILanguage language,
		GrammarContext context,
		ReadOnlySpan<string> args
	)
	{
		Noun? found = context.ArgNoun ?? LiteralNoun(language, args);

		if (found is not Noun noun || GrammarForms.Blank(noun.Text))
		{
			return string.Empty;
		}

		bool plural = IsPlural(language, args, 1, false);

		return language switch
		{
			English english => context.Pronouns is PronounSet owner
				? $"{owner.Possessive} {(plural ? PluralText(english, noun) : noun.Text)}"
				: string.Empty,
			French french => FrenchPossessive(french, context.Forms, noun, plural),
			German german => GermanPossessive(german, context.Forms, noun, plural),
			_ => string.Empty,
		};
	}

	internal static string? Counted(
		ILanguage language,
		GrammarContext context,
		string value,
		ReadOnlySpan<string> args,
		bool inWords
	)
	{
		Noun? noun = context.ArgNoun ?? LiteralNoun(language, args);

		if (value.Length == 0 || noun is null || GrammarForms.Blank(noun.Text))
		{
			return value;
		}

		if (!GrammarForms.TryWhole(value, out long count) || count < 0)
		{
			return language is English english ? $"{value} {PluralText(english, noun)}" : value;
		}

		return language switch
		{
			English english => EnglishCount(english, noun, count, inWords),
			French french => inWords
				? FrenchWordsCount(french, noun, count)
				: DigitsCount(french, noun, count, FrenchSpelling.PluralOf(noun)),
			German german => inWords
				? GermanWordsCount(german, noun, count)
				: GermanDigitsCount(german, noun, count),
			Japanese japanese => inWords
				? japanese.CountInWords(count, noun)
				: japanese.Count(count, noun),
			Chinese chinese => inWords
				? chinese.CountInWords(count, noun)
				: chinese.Count(count, noun),
			_ => value,
		};
	}

	private static string? GermanDigitsCount(German german, Noun noun, long count) =>
		IsOne(german, count) ? DigitsCount(german, noun, count, noun.Text)
		: noun.Plural is null ? null
		: DigitsCount(german, noun, count, noun.Plural);

	private static string? GermanWordsCount(German german, Noun noun, long count)
	{
		if (IsOne(german, count))
		{
			string? one =
				count == 1 ? OneWord(noun, "ein", "eine", "ein") : german.NumberInWords(count);

			return one is null ? null : $"{one} {noun.Text}";
		}

		return noun.Plural is null ? null : $"{german.NumberInWords(count)} {noun.Plural}";
	}

	private static string? FrenchWordsCount(French french, Noun noun, long count)
	{
		bool feminine = noun.Gender == Gender.Feminine;
		string? words = count == 1 && !HasFrenchGender(noun) ? null : french.NumberInWords(count);

		if (words is null)
		{
			return null;
		}

		string agreed =
			feminine && (words == "un" || words.EndsWith("-un", StringComparison.Ordinal))
				? $"{words}e"
				: words;

		return $"{agreed} {(IsOne(french, count) ? noun.Text : FrenchSpelling.PluralOf(noun))}";
	}

	private static string? OneWord(Noun noun, string masculine, string feminine, string neuter) =>
		noun.Gender switch
		{
			Gender.Masculine => masculine,
			Gender.Feminine => feminine,
			Gender.Neuter => neuter,
			_ => null,
		};

	private static string EnglishCount(English english, Noun noun, long count, bool inWords)
	{
		if (noun.Plural is null)
		{
			return inWords
				? english.CountInWords(count, noun.Text)
				: english.Count(count, noun.Text);
		}

		string form = IsOne(english, count) ? noun.Text : noun.Plural;

		if (inWords)
		{
			return count == 0 ? $"no {noun.Plural}" : $"{english.NumberInWords(count)} {form}";
		}

		return $"{english.Digits(count)} {form}";
	}

	private static string DigitsCount(
		LanguageBase language,
		Noun noun,
		long count,
		string plural
	) => $"{language.Digits(count)} {(IsOne(language, count) ? noun.Text : plural)}";

	private static Noun? LiteralNoun(ILanguage language, ReadOnlySpan<string> args) =>
		language is English && args.Length > 0 && !GrammarForms.Blank(args[0])
			? new Noun(args[0])
			: null;

	private static bool IsOne(ILanguage language, long count) =>
		language.PluralOf(count) == PluralCategory.One;

	private static bool IsPlural(
		ILanguage language,
		ReadOnlySpan<string> args,
		int index,
		bool whenAbsent
	) =>
		args.Length <= index
			? whenAbsent
			: !(GrammarForms.TryWhole(args[index], out long count) && IsOne(language, count));

	private static string? PluralText(ILanguage language, Noun noun) =>
		language switch
		{
			English english => noun.Plural ?? english.Plural(noun.Text),
			French => FrenchSpelling.PluralOf(noun),
			_ => noun.Plural,
		};

	private static bool HasFrenchGender(Noun noun) =>
		noun.Gender is Gender.Masculine or Gender.Feminine;

	private static string? FrenchPossessive(
		French french,
		PronounForms? owner,
		Noun noun,
		bool plural
	) =>
		owner is null ? string.Empty
		: plural || owner.IsPlural || HasFrenchGender(noun) ? french.Possessive(owner, noun, plural)
		: null;

	private static string? GermanPossessive(
		German german,
		PronounForms? owner,
		Noun noun,
		bool plural
	)
	{
		if (owner is null)
		{
			return string.Empty;
		}

		bool ownerKnown = owner.IsPlural || owner.Gender != Gender.None;
		bool nounKnown = plural ? noun.Plural is not null : noun.Gender != Gender.None;

		return ownerKnown && nounKnown ? german.Possessive(owner, noun, plural) : null;
	}
}
