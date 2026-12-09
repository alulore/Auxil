namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>The pronoun sets: <c>Pronouns.She.Reflexive</c> is "herself". Use <c>Pronouns.Custom</c> for your own.</summary>
	public EnglishPronouns Pronouns { get; } = new();
}
