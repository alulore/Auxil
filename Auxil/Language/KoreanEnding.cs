namespace Auxil.Language;

/// <summary>How a Korean word ends when it is said, which decides its particles.</summary>
internal enum KoreanEnding
{
	/// <summary>The word does not end in a Hangul syllable or a digit, so its sound is not known.</summary>
	Unknown,

	/// <summary>The last syllable has no final consonant (batchim): 마리, 조리.</summary>
	Vowel,

	/// <summary>The last syllable ends in ㄹ: 물, 서울. It takes 로, not 으로.</summary>
	Rieul,

	/// <summary>The last syllable ends in a final consonant other than ㄹ: 집, 마렌.</summary>
	Consonant,
}
