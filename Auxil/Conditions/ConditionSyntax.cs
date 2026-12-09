using System.Globalization;

namespace Auxil.Conditions;

internal static class ConditionSyntax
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
		"in",
	];

	internal static bool IsKeyword(string name) => Array.IndexOf(Keywords, name) >= 0;

	internal static bool IsIdentifierStart(char c) =>
		c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_';

	internal static bool IsIdentifierPart(char c) => IsIdentifierStart(c) || c is >= '0' and <= '9';

	internal static bool IsIdentifier(string text) =>
		text.Length > 0 && IsIdentifierStart(text[0]) && text.All(IsIdentifierPart);

	internal static string FormatNumber(double value) =>
		value.ToString("R", CultureInfo.InvariantCulture);
}
