using Auxil.Language;

namespace Auxil.Templates;

internal delegate string GrammarApply(
	ILanguage language,
	SlotKind kind,
	PronounSet? person,
	string value,
	ReadOnlySpan<string> args
);
