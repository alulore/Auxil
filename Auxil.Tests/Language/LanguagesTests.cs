using Auxil.Language;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>The language registry.</summary>
public sealed class LanguagesTests
{
	[Fact]
	public void Get()
	{
		Cases.Each(
			(string code, string expected) => Languages.Get(code).Code.ShouldBe(expected),
			[
				("en", "en"),
				("EN", "en"),
				("en-GB", "en"),
				("en_US", "en"),
				("zh-Hans", "zh"),
				("zh-Hant-TW", "zh"),
				(" fr ", "fr"),
				("de-AT", "de"),
				("ru", "ru"),
				("el-GR", "el"),
				("ja-JP", "ja"),
				("ko", "ko"),
			]
		);

		Languages.Get("en").ShouldBeSameAs(Languages.English);
		Languages.Get("fr").ShouldBeSameAs(Languages.French);
		Languages.Get("de").ShouldBeSameAs(Languages.German);
		Languages.Get("ru").ShouldBeSameAs(Languages.Russian);
		Languages.Get("el").ShouldBeSameAs(Languages.Greek);
		Languages.Get("ja").ShouldBeSameAs(Languages.Japanese);
		Languages.Get("ko").ShouldBeSameAs(Languages.Korean);
		Languages.Get("zh").ShouldBeSameAs(Languages.Chinese);

		Cases.Each(
			(string code) =>
				Should
					.Throw<ArgumentException>(() => Languages.Get(code))
					.Message.ShouldContain("Unsupported language"),
			["xx", "pt", "english", "", "  ", "-GB"]
		);
	}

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

	[Fact]
	public void NameAndCulture_AreSetPerLanguage() =>
		Cases.Each(
			(string code, string name) =>
			{
				ILanguage language = Languages.Get(code);

				language.Name.ShouldBe(name);
				language.Culture.TwoLetterISOLanguageName.ShouldBe(code);
				language.ToString().ShouldBe(code);
			},
			[
				("en", "English"),
				("fr", "French"),
				("de", "German"),
				("ru", "Russian"),
				("el", "Greek"),
				("ja", "Japanese"),
				("ko", "Korean"),
				("zh", "Chinese"),
			]
		);
}
