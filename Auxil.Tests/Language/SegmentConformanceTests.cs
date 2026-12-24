namespace Auxil.Tests.Language;

/// <summary>The engines must agree with every line of Unicode's official break tests.</summary>
public sealed class SegmentConformanceTests
{
	[Fact]
	public void WordBreaks()
	{
		SegmentConformance.Words().Failures.ShouldBeEmpty();
		SegmentConformance.Words().Checked.ShouldBe(1944);
	}

	[Fact]
	public void SentenceBreaks()
	{
		SegmentConformance.Sentences().Failures.ShouldBeEmpty();
		SegmentConformance.Sentences().Checked.ShouldBe(512);
	}
}
