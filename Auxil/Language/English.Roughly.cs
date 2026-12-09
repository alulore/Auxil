namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>
	/// A count as a rough amount, for text that should not give exact numbers:
	/// 0 "none", 1 "one", 2 "a couple", 3 to 4 "a few", 5 to 9 "several", 10 to 14 "about a dozen",
	/// 15 to 19 "over a dozen", 20 to 99 "dozens", 100 to 999 "hundreds", 1,000 to 999,999 "thousands",
	/// 1,000,000 and more "millions".
	/// </summary>
	/// <param name="count">The count. It cannot be negative.</param>
	/// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
	public string Roughly(long count)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(count);

		return count switch
		{
			0 => "none",
			1 => NumberInWords(1),
			2 => "a couple",
			< 5 => "a few",
			< 10 => "several",
			< 15 => "about a dozen",
			< 20 => "over a dozen",
			< 100 => "dozens",
			< 1_000 => "hundreds",
			< 1_000_000 => "thousands",
			_ => "millions",
		};
	}

	/// <summary>
	/// A rough amount of a noun, with the bands of <see cref="Roughly(long)" />: "no wolves" (0), "one wolf",
	/// "a couple of wolves", "a few wolves", "several wolves", "about a dozen wolves", "over a dozen wolves",
	/// "dozens of wolves", "hundreds of wolves", "thousands of wolves", "millions of wolves". "of" goes after
	/// "a couple" and after dozens, hundreds, thousands and millions.
	/// </summary>
	/// <param name="count">The count. It cannot be negative.</param>
	/// <param name="noun">The singular noun or noun phrase.</param>
	/// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
	/// <exception cref="ArgumentException">The noun is empty or white space.</exception>
	public string Roughly(long count, string noun)
	{
		string text = EnglishText.Require(noun, nameof(noun));
		ArgumentOutOfRangeException.ThrowIfNegative(count);

		return count switch
		{
			0 => $"no {Plural(text)}",
			1 => $"one {text}",
			2 => $"a couple of {Plural(text)}",
			< 20 => $"{Roughly(count)} {Plural(text)}",
			_ => $"{Roughly(count)} of {Plural(text)}",
		};
	}
}
