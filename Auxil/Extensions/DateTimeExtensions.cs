namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with <see cref="DateTime"/> values.</summary>
[PublicAPI]
public static class DateTimeExtensions
{
	extension(DateTime dateTime)
	{
		/// <summary>Returns the date component of the value.</summary>
		public DateOnly GetDateOnly() => DateOnly.FromDateTime(dateTime);

		/// <summary>Returns the time component of the value.</summary>
		public TimeOnly GetTimeOnly() => TimeOnly.FromDateTime(dateTime);
	}
}
