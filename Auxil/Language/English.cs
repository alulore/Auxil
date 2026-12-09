using System.Collections.Frozen;
using Auxil.Language.Segments;

namespace Auxil.Language;

/// <summary>English: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed class English : LanguageBase
{
	private static readonly FrozenSet<string> StopWords =
		Generated.EnglishStopWords.Words.ToFrozenSet(StringComparer.Ordinal);

	internal English()
		: base(
			"en",
			"English",
			Generated.PluralRules.CardinalEn,
			Generated.PluralRules.OrdinalEn,
			Generated.ListPatternData.En,
			static () => Generated.RbnfEn.Data
		) { }

	internal override bool IsStopWord(string word) => StopWords.Contains(word);

	internal override string Stem(string word) => EnglishStemmer.Stem(word);
}
