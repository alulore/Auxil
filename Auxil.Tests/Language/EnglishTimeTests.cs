using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Relative time phrases.</summary>
public sealed class EnglishTimeTests
{
	[Theory]
	[InlineData(0, "just now")]
	[InlineData(30, "just now")]
	[InlineData(59, "just now")]
	[InlineData(60, "a minute ago")]
	[InlineData(119, "a minute ago")]
	[InlineData(120, "two minutes ago")]
	[InlineData(300, "five minutes ago")]
	[InlineData(600, "ten minutes ago")]
	[InlineData(660, "11 minutes ago")]
	[InlineData(3540, "59 minutes ago")]
	[InlineData(3600, "an hour ago")]
	[InlineData(7199, "an hour ago")]
	[InlineData(10800, "three hours ago")]
	[InlineData(43200, "12 hours ago")]
	[InlineData(86399, "23 hours ago")]
	[InlineData(86400, "yesterday")]
	[InlineData(172799, "yesterday")]
	[InlineData(172800, "two days ago")]
	[InlineData(518400, "six days ago")]
	[InlineData(604800, "a week ago")]
	[InlineData(1209599, "a week ago")]
	[InlineData(1209600, "two weeks ago")]
	[InlineData(1814400, "three weeks ago")]
	[InlineData(2419200, "four weeks ago")]
	[InlineData(2592000, "a month ago")]
	[InlineData(5183999, "a month ago")]
	[InlineData(5184000, "two months ago")]
	[InlineData(15552000, "five months ago")]
	[InlineData(31449600, "11 months ago")]
	[InlineData(31536000, "a year ago")]
	[InlineData(63071999, "a year ago")]
	[InlineData(63072000, "two years ago")]
	[InlineData(315576000, "ten years ago")]
	[InlineData(347133600, "11 years ago")]
	public void TimeAgo_Bands(double seconds, string expected) =>
		Languages.English.TimeAgo(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

	[Theory]
	[InlineData(0, "in a moment")]
	[InlineData(59, "in a moment")]
	[InlineData(60, "in a minute")]
	[InlineData(300, "in five minutes")]
	[InlineData(3600, "in an hour")]
	[InlineData(10800, "in three hours")]
	[InlineData(86400, "tomorrow")]
	[InlineData(259200, "in three days")]
	[InlineData(604800, "in a week")]
	[InlineData(1814400, "in three weeks")]
	[InlineData(2592000, "in a month")]
	[InlineData(10368000, "in three months")]
	[InlineData(31536000, "in a year")]
	[InlineData(94608000, "in three years")]
	public void TimeFromNow_Bands(double seconds, string expected) =>
		Languages.English.TimeFromNow(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

	[Theory]
	[InlineData(-60, "in a minute")]
	[InlineData(-86400, "tomorrow")]
	[InlineData(-10, "in a moment")]
	public void TimeAgo_NegativeLooksAhead(double seconds, string expected) =>
		Languages.English.TimeAgo(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

	[Theory]
	[InlineData(-60, "a minute ago")]
	[InlineData(-86400, "yesterday")]
	[InlineData(-10, "just now")]
	public void TimeFromNow_NegativeLooksBack(double seconds, string expected) =>
		Languages.English.TimeFromNow(TimeSpan.FromSeconds(seconds)).ShouldBe(expected);

	[Theory]
	[InlineData(0, "just now")]
	[InlineData(0.5, "12 hours ago")]
	[InlineData(1, "yesterday")]
	[InlineData(1.9, "yesterday")]
	[InlineData(2, "two days ago")]
	[InlineData(7, "a week ago")]
	[InlineData(14, "two weeks ago")]
	[InlineData(30, "a month ago")]
	[InlineData(90, "two months ago")]
	[InlineData(365, "a year ago")]
	[InlineData(800, "two years ago")]
	[InlineData(-3, "in three days")]
	[InlineData(-1, "tomorrow")]
	public void TimeAgo_Days(double days, string expected) =>
		Languages.English.TimeAgo(days).ShouldBe(expected);

	[Theory]
	[InlineData(0, "in a moment")]
	[InlineData(1, "tomorrow")]
	[InlineData(3, "in three days")]
	[InlineData(0.125, "in three hours")]
	[InlineData(-2, "two days ago")]
	public void TimeFromNow_Days(double days, string expected) =>
		Languages.English.TimeFromNow(days).ShouldBe(expected);

	[Theory]
	[InlineData(double.MaxValue, "29,247 years ago")]
	[InlineData(double.PositiveInfinity, "29,247 years ago")]
	[InlineData(double.MinValue, "in 29,247 years")]
	public void TimeAgo_HugeValuesAreClamped(double days, string expected) =>
		Languages.English.TimeAgo(days).ShouldBe(expected);

	[Fact]
	public void TimeAgo_MinValueDoesNotOverflow() =>
		Languages.English.TimeAgo(TimeSpan.MinValue).ShouldBe("in 29,247 years");

	[Fact]
	public void TimeAgo_NaNIsRejected() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.TimeAgo(double.NaN));

	[Fact]
	public void TimeFromNow_NaNIsRejected() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.TimeFromNow(double.NaN));
}
