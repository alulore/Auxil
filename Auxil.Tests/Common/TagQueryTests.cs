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

	[Fact]
	public void Matches()
	{
		Cases.Each(
			(string[] all, string[] any, string[] none, bool expected) =>
				TagQuery.Create(all, any, none).Matches(Sample()).ShouldBe(expected),
			[.. new TagMatchCases().Select(row => row.Data)]
		);

		TagQuery<string> query = TagQuery.Create(all: ["guard"], none: ["asleep"]);
		Tags<string> tags = Sample();
		tags.Add("asleep");

		query.Matches(tags).ShouldBeFalse();

		Tags<string> tags2 = Tags<string>.Unique(StringComparer.OrdinalIgnoreCase);
		tags2.Add("Guard");

		TagQuery.Create(all: ["guard"]).Matches(tags2).ShouldBeTrue();
	}

	[Fact]
	public void Create()
	{
		TagQuery<string> query = TagQuery.Create(all: ["guard"], none: ["asleep"]);

		query.Matches(Sample()).ShouldBeTrue();
		query.All.ShouldBe(["guard"]);
		query.Any.ShouldBeEmpty();
		query.None.ShouldBe(["asleep"]);

		TagQuery<string> query2 = TagQuery.Create<string>();

		query2.Matches(Tags<string>.Unique()).ShouldBeTrue();
		query2.Matches(Sample()).ShouldBeTrue();

		List<string> all = ["guard"];
		TagQuery<string> query3 = TagQuery.Create(all: all);

		all.Add("mounted");

		query3.All.Count.ShouldBe(1);
		query3.Matches(Sample()).ShouldBeTrue();
	}
}
