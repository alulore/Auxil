using System.Text.Json;

namespace Auxil.Data;

/// <summary>
/// Reads the outline of a data file: where each definition object starts and ends, whether the file is
/// valid JSON at all, and what is wrong with its shape. The file holds one object, or an array of objects.
/// Comments and trailing commas are allowed.
/// </summary>
internal sealed class JsonFileScan
{
	internal static readonly JsonReaderOptions ReaderOptions = new()
	{
		CommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};

	private readonly List<DefinitionSpan> _definitions = [];
	private readonly List<ScanProblem> _problems = [];

	private JsonFileScan() { }

	internal IReadOnlyList<DefinitionSpan> Definitions => _definitions;

	internal IReadOnlyList<ScanProblem> Problems => _problems;

	internal static JsonFileScan Of(ReadOnlyMemory<byte> bytes, SourceMap map)
	{
		JsonFileScan scan = new();

		try
		{
			scan.Read(bytes.Span);
		}
		catch (JsonException exception)
		{
			scan._definitions.Clear();
			scan._problems.Clear();
			long offset = map.OffsetOf(
				exception.LineNumber ?? 0,
				exception.BytePositionInLine ?? 0
			);
			scan._problems.Add(
				new ScanProblem(offset, $"invalid JSON: {JsonMessages.Clean(exception)}")
			);
		}

		return scan;
	}

	private void Read(ReadOnlySpan<byte> span)
	{
		Utf8JsonReader reader = new(span, ReaderOptions);

		if (span.IndexOfAnyExcept(" \t\r\n"u8) < 0)
		{
			_problems.Add(
				new ScanProblem(0, "the file is empty; expected an object or an array of objects")
			);

			return;
		}

		reader.Read();

		if (reader.TokenType == JsonTokenType.StartArray)
		{
			ReadArray(ref reader);
		}
		else
		{
			ReadElement(ref reader, "the file must hold an object or an array of objects");
		}

		reader.Read();
	}

	private void ReadArray(ref Utf8JsonReader reader)
	{
		while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
		{
			ReadElement(ref reader, "expected an object");
		}
	}

	private void ReadElement(ref Utf8JsonReader reader, string notObjectMessage)
	{
		int start = (int)reader.TokenStartIndex;
		JsonTokenType type = reader.TokenType;
		reader.Skip();

		if (type == JsonTokenType.StartObject)
		{
			_definitions.Add(new DefinitionSpan(start, (int)reader.TokenStartIndex + 1));
		}
		else
		{
			_problems.Add(new ScanProblem(start, $"{notObjectMessage}, found {Describe(type)}"));
		}
	}

	private static string Describe(JsonTokenType type) =>
		type switch
		{
			JsonTokenType.StartArray => "an array",
			JsonTokenType.String => "a string",
			JsonTokenType.Number => "a number",
			JsonTokenType.True or JsonTokenType.False => "a boolean",
			_ => "null",
		};
}
