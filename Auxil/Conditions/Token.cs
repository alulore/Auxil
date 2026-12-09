namespace Auxil.Conditions;

internal readonly record struct Token(
	TokenKind Kind,
	int Start,
	int End,
	string Text,
	double Number
);
