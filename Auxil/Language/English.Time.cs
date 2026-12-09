namespace Auxil.Language;

public sealed partial class English
{
	private const int MAX_WORD_NUMBER = 10;
	private const double DAYS_PER_MONTH = 30.4375;
	private const double DAYS_PER_YEAR = 365;

	/// <summary>
	/// How long ago something was, from the elapsed time. There is no calendar, so the amount is rounded down and
	/// "yesterday" means "one day ago" and not "the calendar day before".
	/// <list type="bullet">
	/// <item>Under a minute: "just now".</item>
	/// <item>Under an hour: "a minute ago", "five minutes ago". Under a day: "an hour ago", "three hours ago".</item>
	/// <item>One day: "yesterday". Two to six days: "two days ago". Seven to 13 days: "a week ago". 14 to 29 days:
	/// "two weeks ago", "three weeks ago", "four weeks ago". 30 to 59 days: "a month ago".</item>
	/// <item>60 to 364 days: "two months ago" up to "11 months ago" (30.4375 days per month). 365 to 729 days:
	/// "a year ago". Longer: "two years ago" and on (365 days per year).</item>
	/// <item>Numbers up to ten are words and larger numbers are digits with the group separator: "ten minutes ago",
	/// "12 days ago".</item>
	/// </list>
	/// A negative time is in the future and gives <see cref="TimeFromNow(TimeSpan)" /> for the same distance.
	/// </summary>
	/// <param name="elapsed">The time since the event.</param>
	public string TimeAgo(TimeSpan elapsed) => Distance(elapsed.Ticks);

	/// <summary>
	/// <see cref="TimeAgo(TimeSpan)" /> for a number of days, which may be fractional (0.5 is twelve hours).
	/// Values beyond what <see cref="TimeSpan" /> holds are clamped to its range.
	/// </summary>
	/// <param name="days">The days since the event. Negative is in the future.</param>
	/// <exception cref="ArgumentOutOfRangeException">The value is NaN.</exception>
	public string TimeAgo(double days) => Distance(TicksOf(days));

	/// <summary>
	/// How long until something happens, with the same bands as <see cref="TimeAgo(TimeSpan)" />: "in a moment",
	/// "in a minute", "in five minutes", "in an hour", "tomorrow", "in three days", "in a week", "in two weeks",
	/// "in a month", "in four months", "in a year", "in 12 years". A negative time is in the past and gives
	/// <see cref="TimeAgo(TimeSpan)" /> for the same distance.
	/// </summary>
	/// <param name="remaining">The time until the event.</param>
	public string TimeFromNow(TimeSpan remaining) => Distance(remaining.Ticks, invert: true);

	/// <summary>
	/// <see cref="TimeFromNow(TimeSpan)" /> for a number of days, which may be fractional. Values beyond what
	/// <see cref="TimeSpan" /> holds are clamped to its range.
	/// </summary>
	/// <param name="days">The days until the event. Negative is in the past.</param>
	/// <exception cref="ArgumentOutOfRangeException">The value is NaN.</exception>
	public string TimeFromNow(double days) => Distance(TicksOf(days), invert: true);

	private static long TicksOf(double days)
	{
		if (double.IsNaN(days))
		{
			throw new ArgumentOutOfRangeException(nameof(days), days, "The days are not a number.");
		}

		double ticks = days * TimeSpan.TicksPerDay;
		return ticks >= long.MaxValue ? long.MaxValue
			: ticks <= long.MinValue ? long.MinValue
			: (long)Math.Round(ticks);
	}

	private string Distance(long ticks, bool invert = false)
	{
		bool future = (ticks < 0) != invert;
		long magnitude = ticks == long.MinValue ? long.MaxValue : Math.Abs(ticks);

		if (magnitude < TimeSpan.TicksPerMinute)
		{
			return future ? "in a moment" : "just now";
		}

		if (magnitude / TimeSpan.TicksPerDay == 1)
		{
			return future ? "tomorrow" : "yesterday";
		}

		string amount = Amount(magnitude);
		return future ? $"in {amount}" : $"{amount} ago";
	}

	private string Amount(long ticks)
	{
		long minutes = ticks / TimeSpan.TicksPerMinute;
		long hours = ticks / TimeSpan.TicksPerHour;
		long days = ticks / TimeSpan.TicksPerDay;

		return days switch
		{
			_ when minutes < 60 => Unit(minutes, "minute"),
			_ when hours < 24 => Unit(hours, "hour"),
			< 7 => Unit(days, "day"),
			< 14 => Unit(1, "week"),
			< 30 => Unit(days / 7, "week"),
			< 60 => Unit(1, "month"),
			< 365 => Unit(Math.Max(2, (long)(days / DAYS_PER_MONTH)), "month"),
			< 730 => Unit(1, "year"),
			_ => Unit(Math.Max(2, (long)(days / DAYS_PER_YEAR)), "year"),
		};
	}

	private string Unit(long number, string unit) =>
		number == 1
			? WithArticle(unit)
			: $"{(number <= MAX_WORD_NUMBER ? NumberInWords(number) : GroupedDigits(number))} {unit}s";
}
