using Auxil.Language.Rbnf;

namespace Auxil.Language;

/// <summary>An engine with the indexes of the rule sets the simple API methods use. -1 means missing.</summary>
internal sealed record RbnfSetup(
	RbnfEngine Engine,
	int Cardinal,
	int OrdinalWords,
	int OrdinalNumber
)
{
	/// <summary>Builds the setup for the data of a language.</summary>
	public static RbnfSetup Create(RbnfLanguageData data, PluralRule cardinal, PluralRule ordinal)
	{
		RbnfEngine engine = new(data, cardinal, ordinal);
		return new RbnfSetup(
			engine,
			engine.FindFirst("spellout-numbering", "spellout-cardinal"),
			engine.FindFirst(
				"spellout-ordinal",
				"spellout-ordinal-masculine",
				"spellout-ordinal-neuter"
			)
				is var plain
					and >= 0
				? plain
				: engine.FindFirstWithPrefix("spellout-ordinal-"),
			engine.FindFirst("digits-ordinal-masculine", "digits-ordinal-neuter")
				is var gendered
					and >= 0
				? gendered
				: Math.Max(
					engine.FindFirstWithPrefix("digits-ordinal-"),
					engine.Find("digits-ordinal")
				)
		);
	}
}
