using Auxil.Language;

namespace Auxil.Templates;

internal readonly record struct GrammarContext(
	PronounSet? Pronouns,
	PronounForms? Forms,
	Noun? Noun,
	Noun? ArgNoun
);
