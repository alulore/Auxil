using Auxil.Common.Text;
using Auxil.Utilities;
using JetBrains.Annotations;

namespace Auxil.Tests.Utilities;

[TestSubject(typeof(NewLine))]
public sealed class NewLineTest
{
	[Fact]
	public void GetCharacterByType()
	{
		Cases.Each(
			(NewLineCharacter newLineCharacter, string expected) =>
				NewLine.GetCharacterByType(newLineCharacter).ShouldBe(expected),
			[
				(NewLineCharacter.LineFeed, "\n"),
				(NewLineCharacter.CarriageReturn, "\r"),
				(NewLineCharacter.CarriageReturnLineFeed, "\r\n"),
			]
		);

		Cases.Each(
			(NewLineCharacter newLineCharacter) =>
				Should.Throw<ArgumentOutOfRangeException>(() =>
					NewLine.GetCharacterByType(newLineCharacter)
				),
			[NewLineCharacter.None, NewLineCharacter.Mixed, (NewLineCharacter)999]
		);
	}
}
