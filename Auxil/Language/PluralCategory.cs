namespace Auxil.Language;

/// <summary>A CLDR plural category. Which ones a language uses depends on the language.</summary>
[PublicAPI]
public enum PluralCategory
{
	/// <summary>The category for zero, in languages that have one.</summary>
	Zero,

	/// <summary>The category for one, such as "1 apple" in English.</summary>
	One,

	/// <summary>The category for two, in languages that have a dual.</summary>
	Two,

	/// <summary>The category for a few, such as 2 to 4 in Russian.</summary>
	Few,

	/// <summary>The category for many, such as 5 to 20 in Russian.</summary>
	Many,

	/// <summary>The category for everything else. Every language has it.</summary>
	Other,
}
