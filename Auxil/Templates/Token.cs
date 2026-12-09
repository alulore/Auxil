namespace Auxil.Templates;

internal readonly record struct Token(
	TokenKind Kind,
	int Start,
	int End,
	string Text,
	double Number
);
