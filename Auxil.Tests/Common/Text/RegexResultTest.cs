using Auxil.Common.Text;
using JetBrains.Annotations;

namespace Auxil.Tests.Common.Text;

[TestSubject(typeof(RegexResult))]
public sealed class RegexResultTest
{
	[Fact]
	public void RecordSemantics()
	{
		RegexResult a = new()
		{
			Success = true,
			Pattern = "x",
			InputText = "text",
			StartIndex = 1,
			EndIndex = 2,
			Groups = new Dictionary<string, string> { ["0"] = "x" },
		};

		RegexResult b = new()
		{
			Success = true,
			Pattern = "x",
			InputText = "text",
			StartIndex = 1,
			EndIndex = 2,
			Groups = new Dictionary<string, string> { ["0"] = "x" },
		};

		a.ShouldBe(b);
		a.GetHashCode().ShouldBe(b.GetHashCode());

		RegexResult a2 = new() { Success = true };
		RegexResult b2 = new() { Success = false };

		a2.ShouldNotBe(b2);
	}

	[Fact]
	public void Equals_Works()
	{
		RegexResult result = new() { Success = true };

		result.ShouldNotBe(null);

		RegexResult result2 = new() { Success = true };

		result2.Equals(result2).ShouldBeTrue();

		RegexResult a = new()
		{
			Groups = new Dictionary<string, string> { ["0"] = "x", ["a"] = "y" },
		};

		RegexResult b = new()
		{
			Groups = new Dictionary<string, string> { ["0"] = "x", ["b"] = "z" },
		};

		a.Equals(b).ShouldBeFalse();
		b.Equals(a).ShouldBeFalse();

		RegexResult a2 = new() { Groups = new Dictionary<string, string> { ["0"] = "x" } };

		RegexResult b2 = new() { Groups = new Dictionary<string, string> { ["0"] = "y" } };

		a2.Equals(b2).ShouldBeFalse();
	}

	[Fact]
	public void GetCompleteMatch()
	{
		RegexResult result = new()
		{
			Groups = new Dictionary<string, string> { ["0"] = "matched", ["word"] = "matched" },
		};

		result.GetCompleteMatch().ShouldBe("matched");

		RegexResult result2 = new();

		result2.GetCompleteMatch().ShouldBe(string.Empty);
	}

	[Fact]
	public void GetString()
	{
		RegexResult result = new()
		{
			Groups = new Dictionary<string, string> { ["word"] = "hello" },
		};

		result.GetString("word").ShouldBe("hello");

		RegexResult result2 = new();

		result2.GetString("missing").ShouldBe(string.Empty);
	}

	[Fact]
	public void ToString_ContainsAllFields()
	{
		RegexResult result = new()
		{
			Success = true,
			Pattern = @"\w+",
			InputText = "hello",
			StartIndex = 0,
			EndIndex = 5,
			Groups = new Dictionary<string, string> { ["0"] = "hello" },
		};

		string output = result.ToString();

		output.ShouldContain("Success: True");
		output.ShouldContain(@"Pattern: \w+");
		output.ShouldContain("InputText: hello");
		output.ShouldContain("StartIndex: 0");
		output.ShouldContain("EndIndex: 5");
		output.ShouldContain("hello");
	}
}
