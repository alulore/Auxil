using System.Text.Json;

namespace Auxil.Data;

/// <summary>One data file that is being loaded: its name for messages, its bytes without a byte order mark, and a way to find positions in it.</summary>
internal sealed class SourceFile
{
	private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

	private readonly Lazy<int[]> _tokenStarts;

	internal SourceFile(string displayName, byte[] raw)
	{
		DisplayName = displayName;
		Bytes = raw.AsSpan().StartsWith(ByteOrderMark) ? raw.AsMemory(ByteOrderMark.Length) : raw;
		Map = new SourceMap(Bytes);
		_tokenStarts = new Lazy<int[]>(() => ReadTokenStarts(Bytes));
	}

	internal string DisplayName { get; }

	internal ReadOnlyMemory<byte> Bytes { get; }

	internal SourceMap Map { get; }

	internal RegistryLocation Locate(long offset) => Map.Locate(DisplayName, offset);

	/// <summary>
	/// Finds where the token starts that an error position belongs to. System.Text.Json reports a position
	/// at or just after the end of the offending token, so this is the last token that starts before it.
	/// </summary>
	internal long TokenStartBefore(long offset)
	{
		int[] starts = _tokenStarts.Value;
		int index = Array.BinarySearch(starts, (int)Math.Min(offset, int.MaxValue));
		int before = index >= 0 ? index - 1 : ~index - 1;

		return before < 0 ? 0 : starts[before];
	}

	private static int[] ReadTokenStarts(ReadOnlyMemory<byte> bytes)
	{
		List<int> starts = [];
		Utf8JsonReader reader = new(bytes.Span, JsonFileScan.ReaderOptions);

		while (reader.Read())
		{
			if (reader.TokenType is not (JsonTokenType.EndObject or JsonTokenType.EndArray))
			{
				starts.Add((int)reader.TokenStartIndex);
			}
		}

		return [.. starts];
	}
}
