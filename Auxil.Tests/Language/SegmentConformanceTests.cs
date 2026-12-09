namespace Auxil.Tests.Language;

/// <summary>The engines must agree with every line of Unicode's official break tests.</summary>
public sealed class SegmentConformanceTests
{
	[Fact]
	public void WordBreaks_MatchEveryOfficialTestLine() =>
		SegmentConformance.Words().Failures.ShouldBeEmpty();

	[Fact]
	public void WordBreaks_RanTheWholeOfficialFile() =>
		SegmentConformance.Words().Checked.ShouldBe(1944);

	[Fact]
	public void SentenceBreaks_MatchEveryOfficialTestLine() =>
		SegmentConformance.Sentences().Failures.ShouldBeEmpty();

	[Fact]
	public void SentenceBreaks_RanTheWholeOfficialFile() =>
		SegmentConformance.Sentences().Checked.ShouldBe(512);
}
