using Auxil.Common.Text;
using JetBrains.Annotations;

namespace Auxil.Tests.Common.Text;

[TestSubject(typeof(FuzzySearch))]
public sealed class FuzzySearchTest
{
	[Fact]
	public void FindMatches()
	{
		FuzzySearch fuzzySearch = new(["hello", "world", "hell"]);

		List<FuzzySearchResult> results = fuzzySearch.FindMatches("hello");

		results[0].Text.ShouldBe("hello");
		results.Count.ShouldBe(3);

		FuzzySearchOptions options = new() { IgnoreCharacters = ['a'] };

		FuzzySearch fuzzySearch2 = new(["hello"]);

		List<FuzzySearchResult> results2 = fuzzySearch2.FindMatches("aaa", options);

		results2.Count.ShouldBe(1);
		results2[0].Text.ShouldBe("hello");

		FuzzySearch fuzzySearch3 = new(["hello"]);

		fuzzySearch3.FindMatches("HELLO")[0].Text.ShouldBe("hello");
	}

	[Fact]
	public void FindMatches_RespectsCaseSensitivity()
	{
		FuzzySearchOptions caseSensitive = new() { CaseInsensitive = false };

		FuzzySearch fuzzySearch = new(["hello", "HELLO"]);

		fuzzySearch.FindMatches("HELLO", caseSensitive)[0].Text.ShouldBe("HELLO");

		FuzzySearch fuzzySearch2 = new(["helloworld"]);

		fuzzySearch2.FindMatches("hello world")[0].Text.ShouldBe("helloworld");

		FuzzySearchOptions options = new() { MaxResults = 2 };

		FuzzySearch fuzzySearch3 = new(["one", "two", "three", "four"]);

		fuzzySearch3.FindMatches("o", options).Count.ShouldBe(2);
	}

	[Fact]
	public void FindMatches_ZeroMaxResultsReturnsAll()
	{
		FuzzySearchOptions options = new() { MaxResults = 0 };

		FuzzySearch fuzzySearch = new(["one", "two", "three"]);

		fuzzySearch.FindMatches("o", options).Count.ShouldBe(3);

		FuzzySearch fuzzySearch2 = new(["hello"]);

		fuzzySearch2.FindMatches("").ShouldBeEmpty();
		fuzzySearch2.FindMatches("   ").ShouldBeEmpty();

		FuzzySearch fuzzySearch3 = new(["hello"]);

		fuzzySearch3.FindMatches(null).ShouldBeEmpty();
	}

	[Fact]
	public void FindMatches_ShortSearchWordDoesNotThrow()
	{
		FuzzySearch fuzzySearch = new(["a"]);

		List<FuzzySearchResult> results = fuzzySearch.FindMatches("hello");

		results.Count.ShouldBe(1);
		results[0].Text.ShouldBe("a");

		FuzzySearch fuzzySearch2 = new(["", "hello"]);

		List<FuzzySearchResult> results2 = fuzzySearch2.FindMatches("hello");

		results2[0].Text.ShouldBe("hello");

		FuzzySearch fuzzySearch3 = new(["ab"]);

		fuzzySearch3.FindMatches("a").Count.ShouldBe(1);
	}

	[Fact]
	public void FindMatches_OrdersByScoreDescending()
	{
		FuzzySearch fuzzySearch = new(["xyz", "help", "hello"]);

		List<FuzzySearchResult> results = fuzzySearch.FindMatches("hello");

		results.Select(result => result.Text).ShouldBe(["hello", "help", "xyz"]);

		FuzzySearch fuzzySearch2 = new(["\U0001F643", "\U0001F642"]);

		List<FuzzySearchResult> results2 = fuzzySearch2.FindMatches("\U0001F642");

		results2[0].Text.ShouldBe("\U0001F642");
		results2[0].Score.ShouldBeGreaterThan(results2[1].Score);

		FuzzySearch fuzzySearch3 = new(["\U0001F643", "\U0001F642"]);

		List<FuzzySearchResult> results3 = fuzzySearch3.FindMatches("\U0001F642");

		results3.Select(result => result.Score).ShouldBe([6, 1]);
	}

	[Fact]
	public void FindMatches_MaxScoreCountsGraphemes()
	{
		FuzzySearch fuzzySearch = new(["\U0001F642\U0001F642", "éé"]);

		fuzzySearch.FindMatches("x").Select(result => result.MaxScore).ShouldBe([7, 7]);

		List<string> searchList = Enumerable.Range(1, 200).Select(i => $"item{i}").ToList();
		FuzzySearchOptions parallel = new() { UseParallel = true };

		FuzzySearch fuzzySearch2 = new(searchList);

		List<string> sequential = fuzzySearch2
			.FindMatches("item1", new FuzzySearchOptions())
			.Select(result => result.Text)
			.ToList();

		List<string> parallelResults = fuzzySearch2
			.FindMatches("item1", parallel)
			.Select(result => result.Text)
			.ToList();

		parallelResults.Count.ShouldBe(200);
		parallelResults[0].ShouldBe(sequential[0]);
		parallelResults.OrderBy(result => result).ShouldBe(sequential.OrderBy(result => result));
	}
}
