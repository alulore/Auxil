using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>
/// Korean particles. Each method attaches the right particle of a pair to a word, by whether the word ends in a final
/// consonant (batchim), worked out from the Unicode Hangul syllable arithmetic. A number is judged by how it is read
/// aloud: 3 is 삼, so "3은"; 2 is 이, so "2는"; 10 is 십 and 10000 is 만. A word that ends in a Latin letter or
/// anything else has no known sound, so it gets the written combined form: "Kim은(는)". The word is returned
/// unchanged, in front of the particle. Pass a bare word or name, without trailing punctuation.
/// </summary>
/// <remarks>
/// Grammar reference: National Institute of Korean Language (국립국어원), "표준국어대사전" entries for each particle,
/// and the 한글 맞춤법 rules on particles (제41항). Combined forms such as "은(는)" and "(으)로" are the usual written
/// convention when the sound is unknown.
/// </remarks>
[SuppressMessage(
	"Performance",
	"CA1822:Mark members as static",
	Justification = "Instance API by design: language objects are used polymorphically via ILanguage and Languages.Korean."
)]
public sealed partial class Korean
{
	/// <summary>The topic particle 은 (after a final consonant) or 는 (after a vowel): "마렌은", "조리는".</summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string Topic(string word) => Attach(word, "은", "는", "은(는)", false);

	/// <summary>The subject particle 이 (after a final consonant) or 가 (after a vowel): "마렌이", "조리가".</summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string Subject(string word) => Attach(word, "이", "가", "이(가)", false);

	/// <summary>The object particle 을 (after a final consonant) or 를 (after a vowel): "마렌을", "조리를".</summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string Object(string word) => Attach(word, "을", "를", "을(를)", false);

	/// <summary>
	/// The particle 과 (after a final consonant) or 와 (after a vowel) for "and": "마렌과", "조리와". Note that 과 is
	/// the one after a consonant, the other way round from the other pairs.
	/// </summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string And(string word) => Attach(word, "과", "와", "와(과)", false);

	/// <summary>The same particles as <see cref="And" />, which also mean "with": "마렌과", "조리와".</summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string With(string word) => And(word);

	/// <summary>
	/// The direction (and instrument) particle 으로 (after a final consonant) or 로 (after a vowel or ㄹ): "집으로",
	/// "서울로", "물로".
	/// </summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string Direction(string word) => Attach(word, "으로", "로", "(으)로", true);

	/// <summary>The particle 이나 (after a final consonant) or 나 (after a vowel) for "or": "마렌이나", "조리나".</summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string Or(string word) => Attach(word, "이나", "나", "(이)나", false);

	/// <summary>The casual "and" or "with" particle 이랑 (after a final consonant) or 랑 (after a vowel): "마렌이랑", "조리랑".</summary>
	/// <param name="word">The word or name.</param>
	/// <exception cref="ArgumentException">The word is empty or white space.</exception>
	public string AndInformal(string word) => Attach(word, "이랑", "랑", "(이)랑", false);

	private static string Attach(
		string word,
		string afterConsonant,
		string afterVowel,
		string combined,
		bool rieulTakesVowelForm
	)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(word);

		KoreanEnding ending = KoreanEndings.Of(word);
		string particle = ending switch
		{
			KoreanEnding.Vowel => afterVowel,
			KoreanEnding.Rieul => rieulTakesVowelForm ? afterVowel : afterConsonant,
			KoreanEnding.Consonant => afterConsonant,
			_ => combined,
		};
		return word + particle;
	}
}
