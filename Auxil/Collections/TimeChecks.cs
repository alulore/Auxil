namespace Auxil.Collections;

/// <summary>Argument checks shared by the time-based types.</summary>
internal static class TimeChecks
{
	internal static void RequireFinite(double value, string name)
	{
		if (!double.IsFinite(value))
		{
			throw new ArgumentOutOfRangeException(name, value, "The value must be finite.");
		}
	}

	internal static void RequireFiniteNotNegative(double value, string name)
	{
		if (!double.IsFinite(value) || value < 0.0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				value,
				"The value must be finite and not negative."
			);
		}
	}

	internal static void RequireFinitePositive(double value, string name)
	{
		if (!double.IsFinite(value) || value <= 0.0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				value,
				"The value must be finite and greater than 0."
			);
		}
	}
}
