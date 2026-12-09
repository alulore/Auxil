namespace Auxil.Language;

/// <summary>Helpers the generated plural rules call.</summary>
internal static class PluralMath
{
	/// <summary>CLDR range test: the value is a whole number between <paramref name="low" /> and <paramref name="high" />.</summary>
	public static bool IsIn(decimal value, int low, int high) =>
		value >= low && value <= high && value == decimal.Truncate(value);
}
