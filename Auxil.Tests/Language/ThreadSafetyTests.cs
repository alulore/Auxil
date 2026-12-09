using Auxil.Language;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>Many threads using the same language at once.</summary>
public sealed class ThreadSafetyTests
{
	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("ru")]
	[InlineData("ja")]
	public void NumberInWords_GivesTheSameResultOnEveryThread(string code)
	{
		ILanguage language = Languages.Get(code);
		string expected = language.NumberInWords(1_234_567);

		ParallelCalls.Distinct(1000, () => language.NumberInWords(1_234_567)).ShouldBe([expected]);
	}

	[Fact]
	public void MixedCalls_DoNotInterfere()
	{
		Russian language = Languages.Russian;

		ParallelCalls
			.Distinct(1000, () =>
				language.NumberInWords(21)
				+ "|"
				+ language.NumberInWords(2, "spellout-cardinal-feminine")
				+ "|"
				+ language.JoinList(["a", "b", "c"])
			)
			.ShouldBe(["двадцать один|две|a, b и c"]);
	}
}
