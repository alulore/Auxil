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

	[Theory]
	[InlineData(1, "волк")]
	[InlineData(2, "волка")]
	[InlineData(5, "волков")]
	[InlineData(21, "волк")]
	[InlineData(11, "волков")]
	[InlineData(12, "волков")]
	[InlineData(13, "волков")]
	[InlineData(14, "волков")]
	[InlineData(22, "волка")]
	[InlineData(0, "волков")]
	[InlineData(100, "волков")]
	[InlineData(101, "волк")]
	[InlineData(-5, "волков")]
	[InlineData(-21, "волк")]
	public void ByCount_Russian_PicksTheCategory(long count, string expected) =>
		Languages.Russian.ByCount(count, Wolf).ShouldBe(expected);

	[Fact]
	public void ByCount_Russian_AFractionIsOther() =>
		Languages.Russian.ByCount(1.5m, Wolf).ShouldBe("волка");

	[Fact]
	public void ByCount_Russian_AWholeDecimalUsesItsCategory() =>
		Languages.Russian.ByCount(5m, Wolf).ShouldBe("волков");

	[Fact]
	public void ByCount_English_TrailingZerosChangeTheCategory()
	{
		PluralForms forms = new() { One = "wolf", Other = "wolves" };
		Languages.English.ByCount(1m, forms).ShouldBe("wolf");
		Languages.English.ByCount(1.0m, forms).ShouldBe("wolves");
	}

	[Theory]
	[InlineData(0, "cheval")]
	[InlineData(1, "cheval")]
	[InlineData(2, "chevaux")]
	[InlineData(1000000, "chevaux")]
	public void ByCount_UsesOtherWhenTheCategoryHasNoForm(long count, string expected) =>
		Languages.French.ByCount(count, Horse).ShouldBe(expected);

	[Fact]
	public void ByCount_French_UsesTheManyFormWhenGiven()
	{
		PluralForms forms = new()
		{
			One = "cheval",
			Many = "de chevaux",
			Other = "chevaux",
		};
		Languages.French.ByCount(1000000, forms).ShouldBe("de chevaux");
	}

	[Theory]
	[InlineData(1, "Wolf")]
	[InlineData(3, "Wölfe")]
	public void ByCount_German_PicksOneOrOther(long count, string expected)
	{
		PluralForms forms = new() { One = "Wolf", Other = "Wölfe" };
		Languages.German.ByCount(count, forms).ShouldBe(expected);
	}

	[Theory]
	[InlineData(1, "匹")]
	[InlineData(5, "匹")]
	public void ByCount_LanguagesWithoutPluralsAlwaysUseOther(long count, string expected)
	{
		PluralForms forms = new() { One = "一", Other = "匹" };
		Languages.Japanese.ByCount(count, forms).ShouldBe(expected);
		Languages.Chinese.ByCount(count, forms).ShouldBe(expected);
		Languages.Korean.ByCount(count, forms).ShouldBe(expected);
	}

	[Theory]
	[InlineData(PluralCategory.Zero, "zero")]
	[InlineData(PluralCategory.One, "one")]
	[InlineData(PluralCategory.Two, "two")]
	[InlineData(PluralCategory.Few, "few")]
	[InlineData(PluralCategory.Many, "many")]
	[InlineData(PluralCategory.Other, "other")]
	public void Of_ReturnsTheFormOfEachCategory(PluralCategory category, string expected)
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
	}

	[Theory]
	[InlineData(PluralCategory.Zero)]
	[InlineData(PluralCategory.Two)]
	[InlineData(PluralCategory.Many)]
	public void Of_FallsBackToOther(PluralCategory category) =>
		new PluralForms { Other = "other" }
			.Of(category)
			.ShouldBe("other");
}
