using System.Globalization;

namespace Auxil.Extensions;

/// <summary>Finds longest common subsequences over grapheme clusters, so no emoji or accented letter is ever split.</summary>
internal static class Subsequences
{
	private const int MULTI_CHAR_ID_BASE = 0x10000;
	private const char FIRST_COMBINING_CHAR = '̀';

	/// <summary>Returns the length of the longest common subsequence, in graphemes, using two rows of memory.</summary>
	/// <param name="first">The first text.</param>
	/// <param name="second">The second text.</param>
	public static int LongestLength(string first, string second)
	{
		(int[] firstIds, int[] secondIds, _) = Encode(first, second);

		(int[] longer, int[] shorter) =
			firstIds.Length >= secondIds.Length ? (firstIds, secondIds) : (secondIds, firstIds);

		return LastRow(longer, shorter, reverse: false)[shorter.Length];
	}

	/// <summary>Returns the longest common subsequence, using memory linear in the shorter text.</summary>
	/// <param name="first">The first text.</param>
	/// <param name="second">The second text.</param>
	public static string Longest(string first, string second)
	{
		(int[] firstIds, int[] secondIds, List<string> multiCharGraphemes) = Encode(first, second);
		List<int> found = [];

		Collect(firstIds, secondIds, found);

		return string.Concat(
			found.Select(id =>
				id < MULTI_CHAR_ID_BASE
					? ((char)id).ToString()
					: multiCharGraphemes[id - MULTI_CHAR_ID_BASE]
			)
		);
	}

	private static (int[] First, int[] Second, List<string> MultiCharGraphemes) Encode(
		string first,
		string second
	)
	{
		Dictionary<string, int> ids = [];
		List<string> multiCharGraphemes = [];

		int[] firstIds = EncodeOne(first, ids, multiCharGraphemes);
		int[] secondIds = EncodeOne(second, ids, multiCharGraphemes);

		return (firstIds, secondIds, multiCharGraphemes);
	}

	private static int[] EncodeOne(
		string text,
		Dictionary<string, int> ids,
		List<string> multiCharGraphemes
	)
	{
		if (IsOneCharPerGrapheme(text))
		{
			int[] chars = new int[text.Length];

			for (int i = 0; i < chars.Length; i++)
			{
				chars[i] = text[i];
			}

			return chars;
		}

		List<int> encoded = [];
		TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);

		while (enumerator.MoveNext())
		{
			string grapheme = enumerator.GetTextElement();

			if (grapheme.Length == 1)
			{
				encoded.Add(grapheme[0]);
				continue;
			}

			if (!ids.TryGetValue(grapheme, out int id))
			{
				id = MULTI_CHAR_ID_BASE + multiCharGraphemes.Count;
				ids[grapheme] = id;
				multiCharGraphemes.Add(grapheme);
			}

			encoded.Add(id);
		}

		return [.. encoded];
	}

	private static bool IsOneCharPerGrapheme(string text)
	{
		for (int i = 0; i < text.Length; i++)
		{
			bool startsLineBreakPair =
				text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n';

			if (text[i] >= FIRST_COMBINING_CHAR || startsLineBreakPair)
			{
				return false;
			}
		}

		return true;
	}

	private static int[] LastRow(ReadOnlySpan<int> a, ReadOnlySpan<int> b, bool reverse)
	{
		int[] previous = new int[b.Length + 1];
		int[] current = new int[b.Length + 1];

		for (int i = 0; i < a.Length; i++)
		{
			int x = reverse ? a[^(i + 1)] : a[i];

			for (int j = 1; j <= b.Length; j++)
			{
				int y = reverse ? b[^j] : b[j - 1];

				current[j] = x == y ? previous[j - 1] + 1 : Math.Max(previous[j], current[j - 1]);
			}

			(previous, current) = (current, previous);
		}

		return previous;
	}

	private static void Collect(ReadOnlySpan<int> a, ReadOnlySpan<int> b, List<int> output)
	{
		if (a.IsEmpty || b.IsEmpty)
		{
			return;
		}

		if (a.Length == 1)
		{
			if (b.Contains(a[0]))
			{
				output.Add(a[0]);
			}

			return;
		}

		int middle = a.Length / 2;
		int[] left = LastRow(a[..middle], b, reverse: false);
		int[] right = LastRow(a[middle..], b, reverse: true);
		int split = 0;
		int best = -1;

		for (int k = 0; k <= b.Length; k++)
		{
			int total = left[k] + right[b.Length - k];

			if (total > best)
			{
				best = total;
				split = k;
			}
		}

		Collect(a[..middle], b[..split], output);
		Collect(a[middle..], b[split..], output);
	}
}
