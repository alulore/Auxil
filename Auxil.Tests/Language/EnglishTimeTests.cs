using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Relative time phrases.</summary>
public sealed class EnglishTimeTests
{
	[Fact]
	public void TimeAgo()
	{
		Cases.Each(
			(double seconds, string expected) =>
				Languages.English.TimeAgo(TimeSpan.FromSeconds(seconds)).ShouldBe(expected),
			[
				(0, "just now"),
				(30, "just now"),
				(59, "just now"),
				(60, "a minute ago"),
				(119, "a minute ago"),
				(120, "two minutes ago"),
				(300, "five minutes ago"),
				(600, "ten minutes ago"),
				(660, "11 minutes ago"),
				(3540, "59 minutes ago"),
				(3600, "an hour ago"),
				(7199, "an hour ago"),
				(10800, "three hours ago"),
				(43200, "12 hours ago"),
				(86399, "23 hours ago"),
				(86400, "yesterday"),
				(172799, "yesterday"),
				(172800, "two days ago"),
				(518400, "six days ago"),
				(604800, "a week ago"),
				(1209599, "a week ago"),
				(1209600, "two weeks ago"),
				(1814400, "three weeks ago"),
				(2419200, "four weeks ago"),
				(2592000, "a month ago"),
				(5183999, "a month ago"),
				(5184000, "two months ago"),
				(15552000, "five months ago"),
				(31449600, "11 months ago"),
				(31536000, "a year ago"),
				(63071999, "a year ago"),
				(63072000, "two years ago"),
				(315576000, "ten years ago"),
				(347133600, "11 years ago"),
				(-60, "in a minute"),
				(-86400, "tomorrow"),
				(-10, "in a moment"),
			]
		);

		Cases.Each(
			(double days, string expected) => Languages.English.TimeAgo(days).ShouldBe(expected),
			[
				(0, "just now"),
				(0.5, "12 hours ago"),
				(1, "yesterday"),
				(1.9, "yesterday"),
				(2, "two days ago"),
				(7, "a week ago"),
				(14, "two weeks ago"),
				(30, "a month ago"),
				(90, "two months ago"),
				(365, "a year ago"),
				(800, "two years ago"),
				(-3, "in three days"),
				(-1, "tomorrow"),
				(double.MaxValue, "29,247 years ago"),
				(double.PositiveInfinity, "29,247 years ago"),
				(double.MinValue, "in 29,247 years"),
			]
		);

		Languages.English.TimeAgo(TimeSpan.MinValue).ShouldBe("in 29,247 years");
		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.TimeAgo(double.NaN));
	}

	[Fact]
	public void TimeFromNow()
	{
		Cases.Each(
			(double seconds, string expected) =>
				Languages.English.TimeFromNow(TimeSpan.FromSeconds(seconds)).ShouldBe(expected),
			[
				(0, "in a moment"),
				(59, "in a moment"),
				(60, "in a minute"),
				(300, "in five minutes"),
				(3600, "in an hour"),
				(10800, "in three hours"),
				(86400, "tomorrow"),
				(259200, "in three days"),
				(604800, "in a week"),
				(1814400, "in three weeks"),
				(2592000, "in a month"),
				(10368000, "in three months"),
				(31536000, "in a year"),
				(94608000, "in three years"),
				(-60, "a minute ago"),
				(-86400, "yesterday"),
				(-10, "just now"),
			]
		);

		Cases.Each(
			(double days, string expected) =>
				Languages.English.TimeFromNow(days).ShouldBe(expected),
			[
				(0, "in a moment"),
				(1, "tomorrow"),
				(3, "in three days"),
				(0.125, "in three hours"),
				(-2, "two days ago"),
			]
		);

		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.TimeFromNow(double.NaN));
	}
}
