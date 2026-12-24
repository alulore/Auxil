using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>The built-in and custom pronoun sets.</summary>
public sealed class EnglishPronounTests
{
	private static EnglishPronouns Pronouns => Languages.English.Pronouns;

	[Fact]
	public void HasAllForms()
	{
		Pronouns.He.ShouldBe(
			new PronounSet("he", "him", "his", "his", "himself", false, "is", "was", "has")
		);
		Pronouns.She.ShouldBe(
			new PronounSet("she", "her", "her", "hers", "herself", false, "is", "was", "has")
		);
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
		Pronouns.It.ShouldBe(
			new PronounSet("it", "it", "its", "its", "itself", false, "is", "was", "has")
		);
		Pronouns.I.ShouldBe(
			new PronounSet("I", "me", "my", "mine", "myself", false, "am", "was", "have")
		);
		Pronouns.You.ShouldBe(
			new PronounSet("you", "you", "your", "yours", "yourself", true, "are", "were", "have")
		);
		Pronouns.We.ShouldBe(
			new PronounSet("we", "us", "our", "ours", "ourselves", true, "are", "were", "have")
		);
	}

	[Fact]
	public void Custom()
	{
		Pronouns
			.Custom("xe", "xem", "xyr", "xyrs", "xemself")
			.ShouldBe(
				new PronounSet("xe", "xem", "xyr", "xyrs", "xemself", false, "is", "was", "has")
			);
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
		Pronouns.Custom(" xe ", "xem", "xyr", "xyrs", "xemself").Subject.ShouldBe("xe");

		Cases.Each(
			(
				string subject,
				string objectForm,
				string possessive,
				string possessiveAlone,
				string reflexive
			) =>
				Should.Throw<ArgumentException>(() =>
					Pronouns.Custom(subject, objectForm, possessive, possessiveAlone, reflexive)
				),
			[
				("", "xem", "xyr", "xyrs", "xemself"),
				("xe", " ", "xyr", "xyrs", "xemself"),
				("xe", "xem", "", "xyrs", "xemself"),
				("xe", "xem", "xyr", "", "xemself"),
				("xe", "xem", "xyr", "xyrs", ""),
			]
		);
	}
}
