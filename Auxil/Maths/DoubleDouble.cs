namespace Auxil.Maths;

/// <summary>
/// Error-free transformations that give a floating point result together with its exact rounding error:
/// Knuth's TwoSum, Dekker's FastTwoSum and TwoProduct with Veltkamp's splitting. They use only
/// additions, subtractions and multiplications, so they behave the same on every machine (no fused
/// multiply-add). Two doubles <c>(high, low)</c> then hold a value with about 106 bits.
/// </summary>
internal static class DoubleDouble
{
	private const double SPLITTER = 134217729.0;

	/// <summary>Adds two numbers and returns the sum and its exact rounding error.</summary>
	/// <param name="a">The first number.</param>
	/// <param name="b">The second number.</param>
	/// <param name="error">The exact difference between <c>a + b</c> and the returned sum.</param>
	internal static double TwoSum(double a, double b, out double error)
	{
		double sum = a + b;
		double virtualB = sum - a;
		error = (a - (sum - virtualB)) + (b - virtualB);
		return sum;
	}

	/// <summary>Like <see cref="TwoSum" /> but needs <c>|a| &gt;= |b|</c> or <c>a == 0</c>.</summary>
	/// <param name="a">The larger number.</param>
	/// <param name="b">The smaller number.</param>
	/// <param name="error">The exact difference between <c>a + b</c> and the returned sum.</param>
	internal static double FastTwoSum(double a, double b, out double error)
	{
		double sum = a + b;
		error = b - (sum - a);
		return sum;
	}

	/// <summary>Multiplies two numbers and returns the product and its exact rounding error.</summary>
	/// <param name="a">The first number. Its magnitude stays below 2^995.</param>
	/// <param name="b">The second number. Its magnitude stays below 2^995.</param>
	/// <param name="error">The exact difference between <c>a * b</c> and the returned product.</param>
	internal static double TwoProduct(double a, double b, out double error)
	{
		double product = a * b;
		double aScaled = SPLITTER * a;
		double aHigh = aScaled - (aScaled - a);
		double aLow = a - aHigh;
		double bScaled = SPLITTER * b;
		double bHigh = bScaled - (bScaled - b);
		double bLow = b - bHigh;
		error = (((aHigh * bHigh) - product) + (aHigh * bLow) + (aLow * bHigh)) + (aLow * bLow);
		return product;
	}
}
