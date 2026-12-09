namespace Auxil.Templates;

internal delegate string? GrammarCall(
	GrammarContext context,
	string value,
	ReadOnlySpan<string> args
);
