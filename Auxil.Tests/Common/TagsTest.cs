using Auxil.Common;
using JetBrains.Annotations;

namespace Auxil.Tests.Common;

[TestSubject(typeof(Tags<>))]
public sealed class TagsTest
{
	[Fact]
	public void Unique()
	{
		Tags<string> tags = Tags<string>.Unique();

		tags.Add("a").ShouldBeTrue();
		tags.Add("a").ShouldBeFalse();
		tags.Count("a").ShouldBe(1);

		Tags<string> tags2 = Tags<string>.Unique();
		tags2.Add("a");

		tags2.Consume("a");

		tags2.Has("a").ShouldBeFalse();
		tags2.Count("a").ShouldBe(0);

		Tags<string> tags3 = Tags<string>.Unique();

		tags3.Consume("a");

		tags3.Has("a").ShouldBeFalse();
	}

	[Fact]
	public void Stackable()
	{
		Tags<string> tags = Tags<string>.Stackable();

		tags.Add("a").ShouldBeTrue();
		tags.Add("a").ShouldBeTrue();
		tags.Add("a").ShouldBeTrue();

		tags.Count("a").ShouldBe(3);
		tags.Has("a").ShouldBeTrue();

		Tags<string> tags2 = Tags<string>.Stackable();
		tags2.Add("a");
		tags2.Add("a");

		tags2.Consume("a");

		tags2.Count("a").ShouldBe(1);
		tags2.Has("a").ShouldBeTrue();

		Tags<string> tags3 = Tags<string>.Stackable();
		tags3.Add("a");

		tags3.Consume("a");
		tags3.Consume("a");

		tags3.Has("a").ShouldBeFalse();
		tags3.Count("a").ShouldBe(0);
	}

	[Fact]
	public void Stackable_ConsumeBelowZeroDoesNotGoNegative()
	{
		Tags<string> tags = Tags<string>.Stackable();
		tags.Add("a");

		tags.Consume("a");
		tags.Consume("a");
		tags.Consume("a");

		tags.Has("a").ShouldBeFalse();
		tags.Count("a").ShouldBe(0);
	}

	[Fact]
	public void Remove_RemovesTag()
	{
		Tags<string> tags = Tags<string>.Unique();
		tags.Add("a");
		tags.Add("b");

		tags.Remove("a");

		tags.Has("a").ShouldBeFalse();
		tags.Has("b").ShouldBeTrue();
	}

	[Fact]
	public void Reset_ClearsAllTags()
	{
		Tags<string> tags = Tags<string>.Unique();
		tags.Add("a");
		tags.Add("b");

		tags.Reset();

		tags.Has("a").ShouldBeFalse();
		tags.Has("b").ShouldBeFalse();
	}

	[Fact]
	public void Constructor_DefaultIsUnique()
	{
		Tags<string> tags = new();

		tags.IsStackable.ShouldBeFalse();
		tags.Add("a").ShouldBeTrue();
		tags.Add("a").ShouldBeFalse();
	}

	[Fact]
	public void Factories_SetStackability()
	{
		Tags<string> unique = Tags<string>.Unique();
		Tags<string> stackable = Tags<string>.Stackable();

		unique.IsStackable.ShouldBeFalse();
		stackable.IsStackable.ShouldBeTrue();
	}
}
