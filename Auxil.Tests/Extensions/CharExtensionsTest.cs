using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(CharExtensions))]
public sealed class CharExtensionsTest
{
	[Theory]
	[InlineData('a', 3, "aaa")]
	[InlineData('-', 1, "-")]
	[InlineData('a', 0, "")]
	[InlineData('a', -2, "")]
	public void Repeat(char character, int count, string expected) =>
		character.Repeat(count).ShouldBe(expected);
}
