using System.Text.Json;
using System.Text.Json.Serialization;

namespace Auxil.Common;

/// <summary>Reads and writes an <see cref="Id{T}" /> as a plain JSON string, also as a dictionary key.</summary>
/// <typeparam name="T">The kind of thing the id names.</typeparam>
internal sealed class IdJsonConverter<T> : JsonConverter<Id<T>>
{
	public override Id<T> Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options
	)
	{
		if (reader.TokenType != JsonTokenType.String)
		{
			throw new JsonException($"an id must be text, but got {Describe(ref reader)}");
		}

		return Make(reader.GetString(), reader.TokenStartIndex);
	}

	public override Id<T> ReadAsPropertyName(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options
	) => Make(reader.GetString(), reader.TokenStartIndex);

	public override void Write(Utf8JsonWriter writer, Id<T> value, JsonSerializerOptions options) =>
		writer.WriteStringValue(RequireKey(value));

	public override void WriteAsPropertyName(
		Utf8JsonWriter writer,
		Id<T> value,
		JsonSerializerOptions options
	) => writer.WritePropertyName(RequireKey(value));

	private static Id<T> Make(string? key, long offset)
	{
		string? problem = Id<T>.Problem(key);

		if (problem is not null || key is null)
		{
			throw new JsonException(problem);
		}

		IdReferenceRecorder.Record(typeof(T), key, offset);

		return Id<T>.Parse(key);
	}

	private static string RequireKey(Id<T> value) =>
		value.IsEmpty
			? throw new JsonException($"an empty {Id<T>.Kind} id cannot be written")
			: value.Key;

	private static string Describe(ref Utf8JsonReader reader) =>
		reader.TokenType switch
		{
			JsonTokenType.StartObject => "an object",
			JsonTokenType.StartArray => "a list",
			JsonTokenType.Null => "null",
			_ => System.Text.Encoding.UTF8.GetString(reader.ValueSpan),
		};
}
