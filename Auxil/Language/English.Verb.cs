using Auxil.Language.Generated;

namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>
	/// A verb in the simple present, agreeing with its subject: "go" is "goes" for she and "go" for they,
	/// "be" is "am", "is" or "are", "have" is "has", "try" is "tries", "play" is "plays", "fix" is "fixes",
	/// "watch" is "watches". Modal verbs (can, could, may, might, must, shall, should, will, would, ought) never change.
	/// Only a subject whose <see cref="PronounSet.Is" /> is "is" (he, she, it and singular custom sets) takes the -s
	/// form. For a phrasal verb only the first word changes: "give up" is "gives up". The capitalization of the first
	/// word is kept. Irregular verbs come from the word lists.
	/// </summary>
	/// <param name="baseForm">The base form, such as "go".</param>
	/// <param name="subject">The subject, from <see cref="Pronouns" />.</param>
	/// <exception cref="ArgumentException">The verb is empty or white space.</exception>
	public string Verb(string baseForm, PronounSet subject)
	{
		ArgumentNullException.ThrowIfNull(subject);
		string text = EnglishText.Require(baseForm, nameof(baseForm));
		int split = text.IndexOf(' ', StringComparison.Ordinal);
		string head = split < 0 ? text : text[..split];
		string rest = split < 0 ? string.Empty : text[split..];
		string lower = Culture.TextInfo.ToLower(head);

		if (lower == "be")
		{
			return EnglishText.CaseLike(head, Culture.TextInfo.ToLower(subject.Is)) + rest;
		}

		bool singular = subject.Is == "is";

		if (!singular || EnglishWords.VerbModals.Contains(lower))
		{
			return text;
		}

		return EnglishText.MatchCase(head, lower, ThirdPerson(lower)) + rest;
	}

	private static string ThirdPerson(string lower)
	{
		if (EnglishWords.VerbThirdPerson.TryGetValue(lower, out string? irregular))
		{
			return irregular;
		}

		if (EnglishText.EndsInSibilant(lower) || EnglishText.EndsInConsonantAnd(lower, 'o'))
		{
			return lower + "es";
		}

		return EnglishText.EndsInConsonantAnd(lower, 'y')
			? string.Concat(lower.AsSpan(0, lower.Length - 1), "ies")
			: lower + "s";
	}
}
