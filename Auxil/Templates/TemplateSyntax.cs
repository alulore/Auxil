using Auxil.Conditions;

namespace Auxil.Templates;

internal static class TemplateSyntax
{
	internal static bool IsKeyword(string name) => ConditionSyntax.IsKeyword(name);

	internal static bool IsIdentifierStart(char c) => ConditionSyntax.IsIdentifierStart(c);

	internal static bool IsIdentifierPart(char c) => ConditionSyntax.IsIdentifierPart(c);

	internal static bool IsIdentifier(string text) => ConditionSyntax.IsIdentifier(text);

	internal static bool IsTemplateName(string text) =>
		text.Length > 0
		&& IsIdentifierStart(text[0])
		&& text.All(c => IsIdentifierPart(c) || c is '.' or '-');

	internal static string FormatNumber(double value) => ConditionSyntax.FormatNumber(value);
}
