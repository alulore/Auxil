using Auxil.Common;

namespace Auxil.Tests.Common;

/// <summary>Tests for matching tags against all, any and none lists.</summary>
public sealed class TagsMatchTests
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
				Sample().Matches(all, any, none).ShouldBe(expected),
			[.. new TagMatchCases().Select(row => row.Data)]
		);

		Tags<string>.Unique().Matches().ShouldBeTrue();

		Tags<string> tags = Sample();

		tags.Matches(all: ["guard"]).ShouldBeTrue();
		tags.Matches(any: ["mounted"]).ShouldBeFalse();
		tags.Matches(none: ["tired"]).ShouldBeFalse();
	}

	[Fact]
	public void HasAny_EmptyList_IsNoRequirementSoTrue() =>
		Tags<string>.Unique().HasAny([]).ShouldBeTrue();

	[Fact]
	public void IsTrue()
	{
		Tags<string>.Unique().HasAll([]).ShouldBeTrue();
		Tags<string>.Unique().HasNone([]).ShouldBeTrue();
	}

	[Fact]
	public void HasAllAnyNone_LookAtPresenceNotCounts()
	{
		Tags<string> tags = Tags<string>.Stackable();
		tags.Add("wounded");
		tags.Add("wounded");

		tags.HasAll(["wounded"]).ShouldBeTrue();
		tags.HasAny(["wounded", "x"]).ShouldBeTrue();
		tags.HasNone(["wounded"]).ShouldBeFalse();
	}
}
