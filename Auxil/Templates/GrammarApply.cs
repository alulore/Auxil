using Auxil.Language;

namespace Auxil.Templates;

internal delegate string? GrammarApply(
	ILanguage language,
	SlotKind kind,
	GrammarContext context,
	string value,
	ReadOnlySpan<string> args
);
