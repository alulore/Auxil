using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(DictionaryExtensions))]
public sealed class DictionaryExtensionsTest
{
	[Fact]
	public void GetOrDefault()
	{
		Dictionary<string, int> dictionary = new() { ["a"] = 1 };

		dictionary.GetOrDefault("a", 99).ShouldBe(1);

		Dictionary<string, int> dictionary2 = new() { ["a"] = 1 };

		dictionary2.GetOrDefault("b", 99).ShouldBe(99);

		Dictionary<string, string?> dictionary3 = new() { ["a"] = "value" };

		dictionary3.GetOrDefault("missing", null).ShouldBeNull();
	}

	[Fact]
	public void Merge()
	{
		Dictionary<string, int> receiver = new() { ["a"] = 1, ["b"] = 2 };

		Dictionary<string, int> other = new() { ["b"] = 20, ["c"] = 3 };

		IDictionary<string, int> merged = receiver.Merge(other);

		merged["a"].ShouldBe(1);
		merged["b"].ShouldBe(2);
		merged["c"].ShouldBe(3);

		Dictionary<string, int> receiver2 = new() { ["a"] = 1, ["b"] = 2 };

		Dictionary<string, int> other2 = new() { ["b"] = 20, ["c"] = 3 };

		IDictionary<string, int> merged2 = receiver2.Merge(other2, overrideKey: true);

		merged2["b"].ShouldBe(20);
		merged2["c"].ShouldBe(3);

		Dictionary<string, int> receiver3 = new() { ["a"] = 1 };

		Dictionary<string, int> other3 = new() { ["b"] = 2 };

		receiver3.Merge(other3);

		receiver3.ContainsKey("b").ShouldBeFalse();
	}

	[Fact]
	public void Merge_WithEmptyOtherReturnsCopy()
	{
		Dictionary<string, int> receiver = new() { ["a"] = 1 };

		IDictionary<string, int> merged = receiver.Merge(new Dictionary<string, int>());

		merged.Count.ShouldBe(1);
		merged["a"].ShouldBe(1);
	}
}
