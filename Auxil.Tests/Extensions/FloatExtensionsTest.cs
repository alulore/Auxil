using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(FloatExtensions))]
public sealed class FloatExtensionsTest
{
	[Fact]
	public void ToInt_TruncatesTowardZero() =>
		Cases.Each(
			(float value, int expected) => value.ToInt().ShouldBe(expected),
			[(3.9f, 3), (3.0f, 3), (-3.9f, -3), (0.0f, 0)]
		);

	[Fact]
	public void Round_RoundsToDigits() =>
		Cases.Each(
			(float value, int digits, float expected) => value.Round(digits).ShouldBe(expected),
			[(2.345f, 2, 2.35f), (2.345f, 1, 2.3f), (2.345f, 0, 2f)]
		);
}
