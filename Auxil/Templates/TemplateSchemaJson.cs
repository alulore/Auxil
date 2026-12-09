using System.Text.Json;
using Auxil.Language;

namespace Auxil.Templates;

internal static class TemplateSchemaJson
{
	internal static TemplateSchema Read(JsonElement root)
	{
		if (root.ValueKind != JsonValueKind.Object)
		{
			throw new JsonException("The schema must be a JSON object with a \"slots\" array.");
		}

		TemplateSchema schema = new(ReadLanguage(root));

		foreach (
			JsonProperty property in root.EnumerateObject().Where(item => item.Name != "language")
		)
		{
			ReadTopLevel(schema, property);
		}

		return schema;
	}

	private static ILanguage ReadLanguage(JsonElement root)
	{
		if (!root.TryGetProperty("language", out JsonElement value))
		{
			return Languages.English;
		}

		if (
			value.ValueKind == JsonValueKind.String
			&& Languages.TryGet(value.GetString(), out ILanguage? language)
		)
		{
			return language;
		}

		throw new JsonException(
			$"\"language\" must be one of: {string.Join(", ", Languages.All.Select(item => item.Code))}."
		);
	}

	private static void ReadTopLevel(TemplateSchema schema, JsonProperty property)
	{
		if (property.Name != "slots" || property.Value.ValueKind != JsonValueKind.Array)
		{
			throw new JsonException(
				$"Unexpected \"{property.Name}\" in the schema; only a \"slots\" array and a \"language\" are allowed."
			);
		}

		foreach (JsonElement slot in property.Value.EnumerateArray())
		{
			ReadSlot(schema, slot);
		}
	}

	private static void ReadSlot(TemplateSchema schema, JsonElement slot)
	{
		if (slot.ValueKind != JsonValueKind.Object)
		{
			throw new JsonException("Every entry in \"slots\" must be an object.");
		}

		string name = ReadString(slot, "name");
		string type = ReadString(slot, "type");
		CheckKeys(slot, name, type);

		switch (type)
		{
			case "text":
				schema.Text(name, ReadStrings(slot, "properties"));
				break;
			case "flag":
				schema.Flag(name);
				break;
			case "number":
				schema.Number(name, ReadNumber(slot, "min"), ReadNumber(slot, "max"));
				break;
			case "oneOf":
				schema.OneOf(name, ReadStrings(slot, "values"));
				break;
			case "person":
				schema.Person(name);
				break;
			case "noun":
				schema.Noun(name);
				break;
			default:
				throw new JsonException(
					$"{name}: unknown type \"{type}\"; use text, flag, number, person, noun or oneOf."
				);
		}
	}

	private static void CheckKeys(JsonElement slot, string name, string type)
	{
		string[] allowed = type switch
		{
			"text" => ["name", "type", "properties"],
			"number" => ["name", "type", "min", "max"],
			"oneOf" => ["name", "type", "values"],
			_ => ["name", "type"],
		};

		foreach (JsonProperty property in slot.EnumerateObject())
		{
			if (!allowed.Contains(property.Name))
			{
				throw new JsonException($"{name}: a {type} slot cannot have \"{property.Name}\".");
			}
		}
	}

	private static string ReadString(JsonElement slot, string key)
	{
		if (
			slot.TryGetProperty(key, out JsonElement value)
			&& value.ValueKind == JsonValueKind.String
			&& value.GetString() is string text
		)
		{
			return text;
		}

		throw new JsonException($"Every slot needs a \"{key}\" string.");
	}

	private static string[] ReadStrings(JsonElement slot, string key)
	{
		if (!slot.TryGetProperty(key, out JsonElement value))
		{
			return [];
		}

		if (
			value.ValueKind != JsonValueKind.Array
			|| value.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String)
		)
		{
			throw new JsonException($"\"{key}\" must be an array of strings.");
		}

		return [.. value.EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
	}

	private static double? ReadNumber(JsonElement slot, string key)
	{
		if (!slot.TryGetProperty(key, out JsonElement value))
		{
			return null;
		}

		if (value.ValueKind != JsonValueKind.Number)
		{
			throw new JsonException($"\"{key}\" must be a number.");
		}

		return value.GetDouble();
	}
}
