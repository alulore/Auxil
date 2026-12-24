using Auxil.Common;

namespace Auxil.Tests.Common;

/// <summary>Tests for precompiled tag queries.</summary>
public sealed class TagQueryTests
{
	private static Tags<string> Sample()
	{
		Tags<string> tags = Tags<string>.Unique();
		tags.Add("guard");
		tags.Add("armed");
		tags.Add("tired");

		return tags;
	}

	[Theory]
	[ClassData(typeof(TagMatchCases))]
	public void Matches_GivesTheSameAnswerAsTagsMatches(
		string[] all,
		string[] any,
		string[] none,
		bool expected
	) => TagQuery.Create(all, any, none).Matches(Sample()).ShouldBe(expected);

	[Fact]
	public void Create_WithNamedListsAndCollectionExpressions_InfersTheTagType()
	{
		TagQuery<string> query = TagQuery.Create(all: ["guard"], none: ["asleep"]);

		query.Matches(Sample()).ShouldBeTrue();
		query.All.ShouldBe(["guard"]);
		query.Any.ShouldBeEmpty();
		query.None.ShouldBe(["asleep"]);
	}

	[Fact]
	public void Matches_WhenATagInNoneIsPresent_IsFalse()
	{
		TagQuery<string> query = TagQuery.Create(all: ["guard"], none: ["asleep"]);
		Tags<string> tags = Sample();
		tags.Add("asleep");

		query.Matches(tags).ShouldBeFalse();
	}

	[Fact]
	public void Create_WithNothing_MatchesEverything()
	{
		TagQuery<string> query = TagQuery.Create<string>();

		query.Matches(Tags<string>.Unique()).ShouldBeTrue();
		query.Matches(Sample()).ShouldBeTrue();
	}

	[Fact]
	public void Create_CopiesTheLists_SoLaterChangesDoNotAffectTheQuery()
	{
		List<string> all = ["guard"];
		TagQuery<string> query = TagQuery.Create(all: all);

		all.Add("mounted");

		query.All.Count.ShouldBe(1);
		query.Matches(Sample()).ShouldBeTrue();
	}

	[Fact]
	public void Matches_UsesTheComparerOfTheTags()
	{
		Tags<string> tags = Tags<string>.Unique(StringComparer.OrdinalIgnoreCase);
		tags.Add("Guard");

		TagQuery.Create(all: ["guard"]).Matches(tags).ShouldBeTrue();
	}
}
