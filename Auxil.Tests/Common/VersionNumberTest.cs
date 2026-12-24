using Auxil.Common;
using JetBrains.Annotations;

namespace Auxil.Tests.Common;

[TestSubject(typeof(VersionNumber))]
public sealed class VersionNumberTest
{
	[Fact]
	public void ToString_UsesSemverFormat() =>
		Cases.Each(
			(
				uint major,
				uint minor,
				uint patch,
				uint build,
				VersionDevelopmentStage stage,
				string expected
			) =>
			{
				VersionNumber version = new(major, minor, patch, build, stage);

				version.ToString().ShouldBe(expected);
			},
			[
				(1u, 2u, 3u, 0u, VersionDevelopmentStage.None, "1.2.3"),
				(1u, 2u, 3u, 0u, VersionDevelopmentStage.PreAlpha, "1.2.3-pre"),
				(1u, 2u, 3u, 0u, VersionDevelopmentStage.Alpha, "1.2.3-alpha"),
				(1u, 2u, 3u, 0u, VersionDevelopmentStage.Beta, "1.2.3-beta"),
				(1u, 2u, 3u, 0u, VersionDevelopmentStage.Rc, "1.2.3-rc"),
				(1u, 2u, 3u, 0u, VersionDevelopmentStage.Final, "1.2.3"),
				(1u, 2u, 3u, 5u, VersionDevelopmentStage.None, "1.2.3+5"),
				(1u, 2u, 3u, 5u, VersionDevelopmentStage.Alpha, "1.2.3-alpha+5"),
			]
		);

	[Fact]
	public void Equality()
	{
		VersionNumber a = new(1, 2, 3, 4, VersionDevelopmentStage.Alpha);
		VersionNumber b = new(1, 2, 3, 4, VersionDevelopmentStage.Alpha);

		a.Equals(b).ShouldBeTrue();
		(a == b).ShouldBeTrue();
		(a != b).ShouldBeFalse();

		VersionNumber a2 = new(1, 2, 3);
		VersionNumber b2 = new(1, 2, 4);

		a2.Equals(b2).ShouldBeFalse();
		(a2 == b2).ShouldBeFalse();
		(a2 != b2).ShouldBeTrue();
	}

	[Fact]
	public void GetHashCode_Works()
	{
		VersionNumber a = new(1, 2, 3, 4, VersionDevelopmentStage.Alpha);
		VersionNumber b = new(1, 2, 3, 4, VersionDevelopmentStage.Alpha);

		a.GetHashCode().ShouldBe(b.GetHashCode());

		VersionNumber a2 = new(1, 2, 3);
		VersionNumber b2 = new(2, 0, 0);

		a2.GetHashCode().ShouldNotBe(b2.GetHashCode());
	}

	[Fact]
	public void CompareTo()
	{
		Cases.Each(
			(
				uint majorA,
				uint minorA,
				uint patchA,
				uint majorB,
				uint minorB,
				uint patchB,
				int expected
			) =>
			{
				VersionNumber a = new(majorA, minorA, patchA);
				VersionNumber b = new(majorB, minorB, patchB);

				a.CompareTo(b).ShouldBe(expected);
			},
			[
				(1u, 2u, 3u, 1u, 2u, 4u, -1),
				(1u, 2u, 4u, 1u, 2u, 3u, 1),
				(1u, 2u, 3u, 2u, 0u, 0u, -1),
				(1u, 2u, 3u, 1u, 2u, 3u, 0),
			]
		);

		VersionNumber prerelease = new(1, 2, 3, Stage: VersionDevelopmentStage.Alpha);
		VersionNumber release = new(1, 2, 3);

		prerelease.CompareTo(release).ShouldBeNegative();
		release.CompareTo(prerelease).ShouldBePositive();

		VersionNumber pre = new(1, 2, 3, Stage: VersionDevelopmentStage.PreAlpha);
		VersionNumber alpha = new(1, 2, 3, Stage: VersionDevelopmentStage.Alpha);
		VersionNumber beta = new(1, 2, 3, Stage: VersionDevelopmentStage.Beta);
		VersionNumber rc = new(1, 2, 3, Stage: VersionDevelopmentStage.Rc);

		pre.CompareTo(alpha).ShouldBeNegative();
		alpha.CompareTo(beta).ShouldBeNegative();
		beta.CompareTo(rc).ShouldBeNegative();

		VersionNumber buildZero = new(1, 2, 3, Stage: VersionDevelopmentStage.Alpha);
		VersionNumber buildFive = new(1, 2, 3, 5, VersionDevelopmentStage.Alpha);

		buildZero.CompareTo(buildFive).ShouldBeNegative();
		buildFive.CompareTo(buildZero).ShouldBePositive();

		VersionNumber none = new(1, 2, 3, 4, VersionDevelopmentStage.None);
		VersionNumber final = new(1, 2, 3, 4, VersionDevelopmentStage.Final);

		none.CompareTo(final).ShouldBe(0);
		none.Equals(final).ShouldBeFalse();

		VersionNumber version = new(1, 0, 0);
		IComparable comparable = version;

		comparable.CompareTo(null).ShouldBePositive();
		Should.Throw<ArgumentException>(() => comparable.CompareTo("not a version"));
		comparable.CompareTo(new VersionNumber(1, 0, 0)).ShouldBe(0);
	}

	[Fact]
	public void ComparisonOperators_Work()
	{
		VersionNumber low = new(1, 0, 0);
		VersionNumber high = new(2, 0, 0);

		(low < high).ShouldBeTrue();
		(low <= high).ShouldBeTrue();
		(high > low).ShouldBeTrue();
		(high >= low).ShouldBeTrue();
	}

	[Fact]
	public void Sort_UsesComparison()
	{
		List<VersionNumber> versions =
		[
			new(2, 0, 0),
			new(1, 2, 3, Stage: VersionDevelopmentStage.Alpha),
			new(1, 2, 3),
			new(1, 0, 0),
		];

		versions.Sort();

		versions[0].ShouldBe(new VersionNumber(1, 0, 0));
		versions[1].ShouldBe(new VersionNumber(1, 2, 3, Stage: VersionDevelopmentStage.Alpha));
		versions[2].ShouldBe(new VersionNumber(1, 2, 3));
		versions[3].ShouldBe(new VersionNumber(2, 0, 0));
	}

	[Fact]
	public void BumpMajor_ReturnsNewVersionAndDoesNotMutate()
	{
		VersionNumber version = new(1, 2, 3);

		VersionNumber bumped = version.BumpMajor();

		bumped.ShouldBe(new VersionNumber(2, 0, 0));
		version.ShouldBe(new VersionNumber(1, 2, 3));
	}

	[Fact]
	public void ReturnsNewVersion()
	{
		VersionNumber version = new(1, 2, 3);

		version.BumpMinor().ShouldBe(new VersionNumber(1, 3, 0));

		VersionNumber version2 = new(1, 2, 3);

		version2.BumpPatch().ShouldBe(new VersionNumber(1, 2, 4));
	}

	[Fact]
	public void TryParse()
	{
		Cases.Each(
			(
				string text,
				uint major,
				uint minor,
				uint patch,
				uint build,
				VersionDevelopmentStage stage
			) =>
			{
				VersionNumber.TryParse(text, null, out VersionNumber result).ShouldBeTrue();
				result.ShouldBe(new VersionNumber(major, minor, patch, build, stage));
			},
			[
				("1.2.3", 1u, 2u, 3u, 0u, VersionDevelopmentStage.None),
				("2", 2u, 0u, 0u, 0u, VersionDevelopmentStage.None),
				("1.2", 1u, 2u, 0u, 0u, VersionDevelopmentStage.None),
				("1.2.3-alpha", 1u, 2u, 3u, 0u, VersionDevelopmentStage.Alpha),
				("1.2.3-beta+5", 1u, 2u, 3u, 5u, VersionDevelopmentStage.Beta),
				("1.2.3-pre", 1u, 2u, 3u, 0u, VersionDevelopmentStage.PreAlpha),
				("1.2.3-rc", 1u, 2u, 3u, 0u, VersionDevelopmentStage.Rc),
				("1.2.3+7", 1u, 2u, 3u, 7u, VersionDevelopmentStage.None),
			]
		);

		Cases.Each(
			(string text) =>
			{
				VersionNumber.TryParse(text, null, out VersionNumber result).ShouldBeFalse();
				result.ShouldBe(default);
			},
			["", "abc", "1.x", "1.2.x", "1.2.3.4.5", "1.2.3-unknown", "1.2.3+", "1.2.3+abc"]
		);
	}

	[Fact]
	public void Parse()
	{
		VersionNumber
			.Parse("1.2.3-beta+4", null)
			.ShouldBe(new VersionNumber(1, 2, 3, 4, VersionDevelopmentStage.Beta));
		Should.Throw<FormatException>(() => VersionNumber.Parse("not-a-version", null));
	}

	[Fact]
	public void Deconstruct_YieldsAllComponents()
	{
		VersionNumber version = new(1, 2, 3, 4, VersionDevelopmentStage.Alpha);

		(uint major, uint minor, uint patch, uint build, VersionDevelopmentStage stage) = version;

		major.ShouldBe(1u);
		minor.ShouldBe(2u);
		patch.ShouldBe(3u);
		build.ShouldBe(4u);
		stage.ShouldBe(VersionDevelopmentStage.Alpha);
	}
}
