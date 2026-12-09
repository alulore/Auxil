namespace Auxil.Language;

/// <summary>Joins items with a CLDR list pattern, allocating only the result string.</summary>
internal static class ListFormatter
{
	/// <summary>Joins the items. An empty list gives an empty string and one item is returned as it is.</summary>
	public static string Join(IReadOnlyList<string> items, ListPattern pattern) =>
		items.Count switch
		{
			0 => "",
			1 => items[0],
			2 => string.Concat(items[0], pattern.Two, items[1]),
			_ => string.Create(Length(items, pattern), (items, pattern), Write),
		};

	private static int Length(IReadOnlyList<string> items, ListPattern pattern)
	{
		int length = pattern.Start.Length + pattern.End.Length;
		length += pattern.Middle.Length * (items.Count - 3);

		for (int i = 0; i < items.Count; i++)
		{
			length += items[i].Length;
		}

		return length;
	}

	private static void Write(
		Span<char> target,
		(IReadOnlyList<string> Items, ListPattern Pattern) state
	)
	{
		IReadOnlyList<string> items = state.Items;
		int last = items.Count - 1;
		int position = 0;

		for (int i = 0; i <= last; i++)
		{
			position += Copy(items[i], target[position..]);

			if (i < last)
			{
				string separator = i switch
				{
					0 => state.Pattern.Start,
					_ when i == last - 1 => state.Pattern.End,
					_ => state.Pattern.Middle,
				};
				position += Copy(separator, target[position..]);
			}
		}
	}

	private static int Copy(string text, Span<char> target)
	{
		text.CopyTo(target);
		return text.Length;
	}
}
