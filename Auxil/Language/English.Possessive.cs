namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>
	/// The possessive of a noun or name: "Maren's", "James's" or, with
	/// <see cref="PossessiveStyle.ApostropheOnlyAfterS" />, "James'". The apostrophe is the plain <c>'</c>. An all-caps
	/// word gets <c>'S</c>. Leading and trailing white space is removed.
	/// Pronouns are not handled here: use <see cref="Pronouns" /> (<see cref="PronounSet.Possessive" />).
	/// </summary>
	/// <param name="noun">The noun, name or noun phrase.</param>
	/// <param name="style">How a singular noun that ends in s is written.</param>
	/// <param name="plural">
	/// The noun is a plural. The method does not guess it. A plural ending in s takes only an apostrophe
	/// ("wolves'", "Joneses'") and any other plural takes 's ("children's", "people's").
	/// </param>
	/// <exception cref="ArgumentException">The noun is empty or white space.</exception>
	public string Possessive(
		string noun,
		PossessiveStyle style = PossessiveStyle.AddApostropheS,
		bool plural = false
	)
	{
		string text = EnglishText.Require(noun, nameof(noun));
		bool endsInS = text[^1] is 's' or 'S';
		bool shouting = text.Length >= 2 && char.IsUpper(text[^1]) && char.IsUpper(text[^2]);

		if (endsInS && (plural || style == PossessiveStyle.ApostropheOnlyAfterS))
		{
			return text + "'";
		}

		return $"{text}'{(shouting ? Culture.TextInfo.ToUpper("s") : "s")}";
	}
}
