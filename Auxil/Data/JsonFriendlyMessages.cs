using System.Text.Json;
using System.Text.RegularExpressions;
using Auxil.Common.Text;

namespace Auxil.Data;

/// <summary>
/// Rewrites the messages of System.Text.Json for definition errors into plain words, such as
/// <c>unknown property 'hom' in npc</c> with <c>Did you mean 'home'?</c>. A message that is not
/// recognised is passed on cleaned, so nothing is lost.
/// </summary>
internal static partial class JsonFriendlyMessages
{
	private const int MAX_SHOWN_LENGTH = 30;

	[GeneratedRegex(
		"^The JSON property '(?<name>[^']*)' could not be mapped to any .NET member contained in type '(?<type>[^']*)'",
		RegexOptions.None,
		matchTimeoutMilliseconds: 1000
	)]
	private static partial Regex UnknownProperty();

	[GeneratedRegex(
		"was missing required properties including: (?<names>.*)$",
		RegexOptions.None,
		matchTimeoutMilliseconds: 1000
	)]
	private static partial Regex MissingProperties();

	[GeneratedRegex(
		"^The JSON value could not be converted to (?<type>[^\\s]+)$",
		RegexOptions.None,
		matchTimeoutMilliseconds: 1000
	)]
	private static partial Regex WrongType();

	internal static JsonFriendlyMessage Describe(
		JsonException exception,
		SourceFile file,
		long tokenOffset,
		DefinitionInfo definition
	)
	{
		string message = JsonMessages.Clean(exception, false);
		Match unknown = UnknownProperty().Match(message);

		if (unknown.Success)
		{
			return Unknown(unknown, definition);
		}

		Match missing = MissingProperties().Match(message);

		if (missing.Success)
		{
			string names = missing.Groups["names"].Value.TrimEnd('.');

			return new JsonFriendlyMessage($"missing {names}", null, true);
		}

		Match wrong = WrongType().Match(message);

		return wrong.Success
			? new JsonFriendlyMessage(
				$"'{LastName(exception.Path)}' must be {Expected(wrong.Groups["type"].Value)}, but got {file.DescribeValueAt(tokenOffset, MAX_SHOWN_LENGTH)}{PathSuffix(exception.Path)}",
				null,
				false
			)
			: new JsonFriendlyMessage($"{message}{PathSuffix(exception.Path)}", null, false);
	}

	private static JsonFriendlyMessage Unknown(Match unknown, DefinitionInfo definition)
	{
		string name = unknown.Groups["name"].Value;
		string type = unknown.Groups["type"].Value;
		bool isDefinition = type == definition.TypeFullName;
		string where = isDefinition
			? definition.Kind
			: type[(type.LastIndexOf('.', StringComparison.Ordinal) + 1)..];
		string? hint = isDefinition ? Suggest.Hint(name, definition.PropertyNames) : null;

		return new JsonFriendlyMessage($"unknown property '{name}' in {where}", hint, false);
	}

	private static string PathSuffix(string? path) =>
		path is not null && path.Contains('[', StringComparison.Ordinal)
			? $" (at {path})"
			: string.Empty;

	private static string LastName(string? path)
	{
		string text = path ?? "$";
		int dot = text.LastIndexOf('.', StringComparison.Ordinal);

		return dot < 0 ? text : text[(dot + 1)..];
	}

	private static string Expected(string typeName) =>
		typeName switch
		{
			"System.Int16"
			or "System.Int32"
			or "System.Int64"
			or "System.Byte"
			or "System.SByte"
			or "System.UInt16"
			or "System.UInt32"
			or "System.UInt64" => "a whole number",
			"System.Single" or "System.Double" or "System.Decimal" => "a number",
			"System.String" => "text",
			"System.Boolean" => "true or false",
			_ when typeName.Contains("Dictionary", StringComparison.Ordinal) => "an object",
			_ when typeName.Contains("List", StringComparison.Ordinal)
					|| typeName.EndsWith("[]", StringComparison.Ordinal) => "a list",
			_ => $"a valid {typeName[(typeName.LastIndexOf('.', StringComparison.Ordinal) + 1)..]}",
		};
}
