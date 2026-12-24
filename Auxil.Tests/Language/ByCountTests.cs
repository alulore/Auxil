using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>The noun form picked by count, from the CLDR plural categories.</summary>
public sealed class ByCountTests
{
	private static readonly PluralForms Wolf = new()
	{
		One = "волк",
		Few = "волка",
		Many = "волков",
		Other = "волка",
	};

	private static readonly PluralForms Horse = new() { One = "cheval", Other = "chevaux" };

	[Fact]
	public void ByCount()
	{
		Cases.Each(
			(long count, string expected) =>
				Languages.Russian.ByCount(count, Wolf).ShouldBe(expected),
			[
				(1, "волк"),
				(2, "волка"),
				(5, "волков"),
				(21, "волк"),
				(11, "волков"),
				(12, "волков"),
				(13, "волков"),
				(14, "волков"),
				(22, "волка"),
				(0, "волков"),
				(100, "волков"),
				(101, "волк"),
				(-5, "волков"),
				(-21, "волк"),
			]
		);

		Languages.Russian.ByCount(1.5m, Wolf).ShouldBe("волка");
		Languages.Russian.ByCount(5m, Wolf).ShouldBe("волков");

		PluralForms forms = new() { One = "wolf", Other = "wolves" };
		Languages.English.ByCount(1m, forms).ShouldBe("wolf");
		Languages.English.ByCount(1.0m, forms).ShouldBe("wolves");

		Cases.Each(
			(long count, string expected) =>
				Languages.French.ByCount(count, Horse).ShouldBe(expected),
			[(0, "cheval"), (1, "cheval"), (2, "chevaux"), (1000000, "chevaux")]
		);

		PluralForms forms2 = new()
		{
			One = "cheval",
			Many = "de chevaux",
			Other = "chevaux",
		};
		Languages.French.ByCount(1000000, forms2).ShouldBe("de chevaux");

		Cases.Each(
			(long count, string expected) =>
			{
				PluralForms forms3 = new() { One = "Wolf", Other = "Wölfe" };
				Languages.German.ByCount(count, forms3).ShouldBe(expected);
			},
			[(1, "Wolf"), (3, "Wölfe")]
		);

		Cases.Each(
			(long count, string expected) =>
			{
				PluralForms forms3 = new() { One = "一", Other = "匹" };
				Languages.Japanese.ByCount(count, forms3).ShouldBe(expected);
				Languages.Chinese.ByCount(count, forms3).ShouldBe(expected);
				Languages.Korean.ByCount(count, forms3).ShouldBe(expected);
			},
			[(1, "匹"), (5, "匹")]
		);
	}

	[Fact]
	public void Of()
	{
		Cases.Each(
			(PluralCategory category, string expected) =>
			{
				PluralForms forms = new()
				{
					Zero = "zero",
					One = "one",
					Two = "two",
					Few = "few",
					Many = "many",
					Other = "other",
				};
				forms.Of(category).ShouldBe(expected);
			},
			[
				(PluralCategory.Zero, "zero"),
				(PluralCategory.One, "one"),
				(PluralCategory.Two, "two"),
				(PluralCategory.Few, "few"),
				(PluralCategory.Many, "many"),
				(PluralCategory.Other, "other"),
			]
		);

		Cases.Each(
			(PluralCategory category) =>
				new PluralForms { Other = "other" }
					.Of(category)
					.ShouldBe("other"),
			[PluralCategory.Zero, PluralCategory.Two, PluralCategory.Many]
		);
	}
}
