namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>
	/// A count in digits with its noun: "1 wolf", "3 wolves", "0 wolves", "1,000 wolves". The group separator comes
	/// from the CLDR English number symbols.
	/// </summary>
	/// <param name="count">The count.</param>
	/// <param name="noun">The singular noun or noun phrase.</param>
	/// <exception cref="ArgumentException">The noun is empty or white space.</exception>
	public string Count(long count, string noun) =>
		$"{GroupedDigits(count)} {PluralFor(count, noun)}";

	/// <summary>
	/// A count in words with its noun: "one wolf", "three wolves", "twenty-one wolves". Zero is "no wolves", which
	/// reads better than "zero wolves". A negative count starts with "minus".
	/// </summary>
	/// <param name="count">The count.</param>
	/// <param name="noun">The singular noun or noun phrase.</param>
	/// <exception cref="ArgumentException">The noun is empty or white space.</exception>
	public string CountInWords(long count, string noun) =>
		count == 0 ? $"no {Plural(noun)}" : $"{NumberInWords(count)} {PluralFor(count, noun)}";
}
