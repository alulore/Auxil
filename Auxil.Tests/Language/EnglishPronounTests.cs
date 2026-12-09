using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>The built-in and custom pronoun sets.</summary>
public sealed class EnglishPronounTests
{
	private static EnglishPronouns Pronouns => Languages.English.Pronouns;

	[Fact]
	public void He_HasAllForms() =>
		Pronouns.He.ShouldBe(
			new PronounSet("he", "him", "his", "his", "himself", false, "is", "was", "has")
		);

	[Fact]
	public void She_HasAllForms() =>
		Pronouns.She.ShouldBe(
			new PronounSet("she", "her", "her", "hers", "herself", false, "is", "was", "has")
		);

	[Fact]
	public void They_HasAllForms() =>
		Pronouns.They.ShouldBe(
			new PronounSet(
				"they",
				"them",
				"their",
				"theirs",
				"themselves",
				true,
				"are",
				"were",
				"have"
			)
		);

	[Fact]
	public void It_HasAllForms() =>
		Pronouns.It.ShouldBe(
			new PronounSet("it", "it", "its", "its", "itself", false, "is", "was", "has")
		);

	[Fact]
	public void I_HasAllForms() =>
		Pronouns.I.ShouldBe(
			new PronounSet("I", "me", "my", "mine", "myself", false, "am", "was", "have")
		);

	[Fact]
	public void You_HasAllForms() =>
		Pronouns.You.ShouldBe(
			new PronounSet("you", "you", "your", "yours", "yourself", true, "are", "were", "have")
		);

	[Fact]
	public void We_HasAllForms() =>
		Pronouns.We.ShouldBe(
			new PronounSet("we", "us", "our", "ours", "ourselves", true, "are", "were", "have")
		);

	[Fact]
	public void Custom_SingularAgreesLikeHe() =>
		Pronouns
			.Custom("xe", "xem", "xyr", "xyrs", "xemself")
			.ShouldBe(
				new PronounSet("xe", "xem", "xyr", "xyrs", "xemself", false, "is", "was", "has")
			);

	[Fact]
	public void Custom_PluralAgreesLikeThey() =>
		Pronouns
			.Custom("they", "them", "their", "theirs", "themself", plural: true)
			.ShouldBe(
				new PronounSet(
					"they",
					"them",
					"their",
					"theirs",
					"themself",
					true,
					"are",
					"were",
					"have"
				)
			);

	[Fact]
	public void Custom_TrimsForms() =>
		Pronouns.Custom(" xe ", "xem", "xyr", "xyrs", "xemself").Subject.ShouldBe("xe");

	[Theory]
	[InlineData("", "xem", "xyr", "xyrs", "xemself")]
	[InlineData("xe", " ", "xyr", "xyrs", "xemself")]
	[InlineData("xe", "xem", "", "xyrs", "xemself")]
	[InlineData("xe", "xem", "xyr", "", "xemself")]
	[InlineData("xe", "xem", "xyr", "xyrs", "")]
	public void Custom_RejectsEmptyForms(
		string subject,
		string objectForm,
		string possessive,
		string possessiveAlone,
		string reflexive
	) =>
		Should.Throw<ArgumentException>(() =>
			Pronouns.Custom(subject, objectForm, possessive, possessiveAlone, reflexive)
		);
}
