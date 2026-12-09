using System.Text;

namespace Auxil.Data;

/// <summary>Turns byte offsets in UTF-8 text into lines and columns, and the other way round. Lines end at <c>\n</c>.</summary>
internal sealed class SourceMap
{
	private readonly ReadOnlyMemory<byte> _bytes;
	private readonly List<int> _lineStarts = [0];

	internal SourceMap(ReadOnlyMemory<byte> bytes)
	{
		_bytes = bytes;
		ReadOnlySpan<byte> span = bytes.Span;

		for (int i = 0; i < span.Length; i++)
		{
			if (span[i] == (byte)'\n')
			{
				_lineStarts.Add(i + 1);
			}
		}
	}

	internal long OffsetOf(long line, long byteInLine)
	{
		int index = (int)Math.Clamp(line, 0, _lineStarts.Count - 1);

		return Math.Min(_lineStarts[index] + byteInLine, _bytes.Length);
	}

	internal RegistryLocation Locate(string file, long offset)
	{
		int clamped = (int)Math.Clamp(offset, 0, _bytes.Length);
		int index = _lineStarts.BinarySearch(clamped);
		int line = index >= 0 ? index : ~index - 1;
		int lineStart = _lineStarts[line];
		int column = Encoding.UTF8.GetCharCount(_bytes.Span[lineStart..clamped]) + 1;

		return new RegistryLocation(file, line + 1, column);
	}
}
