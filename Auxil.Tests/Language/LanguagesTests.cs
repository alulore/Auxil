using Auxil.Language;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>The language registry.</summary>
public sealed class LanguagesTests
{
	[Theory]
	[InlineData("en", "en")]
	[InlineData("EN", "en")]
	[InlineData("en-GB", "en")]
	[InlineData("en_US", "en")]
	[InlineData("zh-Hans", "zh")]
	[InlineData("zh-Hant-TW", "zh")]
	[InlineData(" fr ", "fr")]
	[InlineData("de-AT", "de")]
	[InlineData("ru", "ru")]
	[InlineData("el-GR", "el")]
	[InlineData("ja-JP", "ja")]
	[InlineData("ko", "ko")]
	public void Get_AcceptsCodesWithRegionAndScript(string code, string expected) =>
		Languages.Get(code).Code.ShouldBe(expected);

	[Fact]
	public void Get_ReturnsTheSameInstanceAsTheProperty()
	{
		Languages.Get("en").ShouldBeSameAs(Languages.English);
		Languages.Get("fr").ShouldBeSameAs(Languages.French);
		Languages.Get("de").ShouldBeSameAs(Languages.German);
		Languages.Get("ru").ShouldBeSameAs(Languages.Russian);
		Languages.Get("el").ShouldBeSameAs(Languages.Greek);
		Languages.Get("ja").ShouldBeSameAs(Languages.Japanese);
		Languages.Get("ko").ShouldBeSameAs(Languages.Korean);
		Languages.Get("zh").ShouldBeSameAs(Languages.Chinese);
	}

	[Theory]
	[InlineData("xx")]
	[InlineData("pt")]
	[InlineData("english")]
	[InlineData("")]
	[InlineData("  ")]
	[InlineData("-GB")]
	public void Get_UnknownCodeThrows(string code) =>
		Should
			.Throw<ArgumentException>(() => Languages.Get(code))
			.Message.ShouldContain("Unsupported language");

	[Fact]
	public void TryGet_ReportsUnknownCodesWithoutThrowing()
	{
		Languages.TryGet("fr-CA", out ILanguage? french).ShouldBeTrue();
		french.ShouldBeSameAs(Languages.French);
		Languages.TryGet("xx", out ILanguage? unknown).ShouldBeFalse();
		unknown.ShouldBeNull();
		Languages.TryGet(null, out ILanguage? none).ShouldBeFalse();
		none.ShouldBeNull();
	}

	[Fact]
	public void All_HasEightDistinctLanguages()
	{
		Languages.All.Count.ShouldBe(8);
		Languages.All.Select(l => l.Code).Distinct().Count().ShouldBe(8);
	}

	[Theory]
	[InlineData("en", "English")]
	[InlineData("fr", "French")]
	[InlineData("de", "German")]
	[InlineData("ru", "Russian")]
	[InlineData("el", "Greek")]
	[InlineData("ja", "Japanese")]
	[InlineData("ko", "Korean")]
	[InlineData("zh", "Chinese")]
	public void NameAndCulture_AreSetPerLanguage(string code, string name)
	{
		ILanguage language = Languages.Get(code);

		language.Name.ShouldBe(name);
		language.Culture.TwoLetterISOLanguageName.ShouldBe(code);
		language.ToString().ShouldBe(code);
	}
}
