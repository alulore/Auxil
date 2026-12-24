using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(CharExtensions))]
public sealed class CharExtensionsTest
{
	[Fact]
	public void Repeat() =>
		Cases.Each(
			(char character, int count, string expected) =>
				character.Repeat(count).ShouldBe(expected),
			[('a', 3, "aaa"), ('-', 1, "-"), ('a', 0, ""), ('a', -2, "")]
		);
}
