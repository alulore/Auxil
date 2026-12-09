using System.Globalization;

namespace Auxil.Templates;

internal static class TemplateSyntax
{
	private static readonly string[] Keywords =
	[
		"if",
		"else",
		"end",
		"and",
		"or",
		"not",
		"true",
		"false",
	];

	internal static bool IsKeyword(string name) => Array.IndexOf(Keywords, name) >= 0;

	internal static bool IsIdentifierStart(char c) =>
		c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_';

	internal static bool IsIdentifierPart(char c) => IsIdentifierStart(c) || c is >= '0' and <= '9';

	internal static bool IsIdentifier(string text) =>
		text.Length > 0 && IsIdentifierStart(text[0]) && text.All(IsIdentifierPart);

	internal static bool IsTemplateName(string text) =>
		text.Length > 0
		&& IsIdentifierStart(text[0])
		&& text.All(c => IsIdentifierPart(c) || c is '.' or '-');

	internal static string FormatNumber(double value) =>
		value.ToString("R", CultureInfo.InvariantCulture);
}
