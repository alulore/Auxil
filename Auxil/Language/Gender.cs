namespace Auxil.Language;

/// <summary>The grammatical gender of a noun or pronoun. Which ones a language uses depends on the language.</summary>
[PublicAPI]
public enum Gender
{
	/// <summary>Not given. A language that needs a gender throws for it.</summary>
	None,

	/// <summary>Masculine: French "le loup", German "der Wolf", Russian "он".</summary>
	Masculine,

	/// <summary>Feminine: French "la maison", German "die Katze", Russian "она".</summary>
	Feminine,

	/// <summary>Neuter: German "das Haus", Russian "оно". French has no neuter.</summary>
	Neuter,
}
