using System.Text.Json;

namespace Auxil.Utilities;

/// <summary>Provides JSON serialization helpers built on System.Text.Json. The class lives in the Utilities namespace because a <c>Json</c> class inside a <c>.Json</c> namespace would be shadowed by the namespace at call sites.</summary>
[PublicAPI]
public static class Json
{
	private static readonly JsonSerializerOptions DefaultOptions = new() { WriteIndented = true };

	/// <summary>Serializes the value to an indented JSON string.</summary>
	/// <param name="value">The value to serialize.</param>
	/// <param name="options">Optional serializer options; defaults to indented output.</param>
	public static string Serialize<T>(T? value, JsonSerializerOptions? options = null) =>
		JsonSerializer.Serialize(value, options ?? DefaultOptions);

	/// <summary>Deserializes a JSON string into a value.</summary>
	/// <param name="jsonText">The JSON text.</param>
	/// <param name="options">Optional serializer options, such as case-insensitive names; defaults to the plain defaults.</param>
	public static T? Deserialize<T>(string jsonText, JsonSerializerOptions? options = null)
	{
		ArgumentNullException.ThrowIfNull(jsonText);

		return JsonSerializer.Deserialize<T>(jsonText, options);
	}

	/// <summary>
	/// Deserializes JSON that is either one value or an array of values into a list: an array gives its
	/// items, any other value gives a list of that one item. Null entries are left out, so the list never
	/// holds null, and the whole text <c>null</c> gives an empty list.
	/// </summary>
	/// <param name="jsonText">The JSON text.</param>
	/// <param name="options">Optional serializer options, such as case-insensitive names; defaults to the plain defaults.</param>
	/// <returns>The deserialized items, or an empty list for empty, whitespace, or <c>null</c> JSON.</returns>
	/// <exception cref="JsonException">The text is not valid JSON, or a value cannot be read as <typeparamref name="T" />.</exception>
	public static List<T> DeserializeSingleOrList<T>(
		string jsonText,
		JsonSerializerOptions? options = null
	)
	{
		ArgumentNullException.ThrowIfNull(jsonText);

		if (string.IsNullOrWhiteSpace(jsonText))
		{
			return [];
		}

		using JsonDocument document = JsonDocument.Parse(jsonText);
		JsonElement root = document.RootElement;
		IEnumerable<JsonElement> elements =
			root.ValueKind == JsonValueKind.Array ? root.EnumerateArray() : [root];

		return
		[
			.. elements
				.Where(element => element.ValueKind != JsonValueKind.Null)
				.Select(element => element.Deserialize<T>(options))
				.OfType<T>(),
		];
	}
}
