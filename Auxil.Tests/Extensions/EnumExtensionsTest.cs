using Auxil.Common;
using Auxil.Common.Text;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(EnumExtensions))]
public sealed class EnumExtensionsTest
{
	[Fact]
	public void GetStringValue()
	{
		Cases.Each(
			(VersionDevelopmentStage stage, string expected) =>
				stage.GetStringValue().ShouldBe(expected),
			[
				(VersionDevelopmentStage.None, ""),
				(VersionDevelopmentStage.PreAlpha, "pre"),
				(VersionDevelopmentStage.Alpha, "alpha"),
				(VersionDevelopmentStage.Beta, "beta"),
				(VersionDevelopmentStage.Rc, "rc"),
				(VersionDevelopmentStage.Final, ""),
			]
		);

		NewLineCharacter.LineFeed.GetStringValue().ShouldBe(string.Empty);
		NewLineCharacter.None.GetStringValue().ShouldBe(string.Empty);

		((VersionDevelopmentStage)99).GetStringValue().ShouldBe(string.Empty);

		VersionDevelopmentStage.Alpha.GetStringValue().ShouldBe("alpha");
		VersionDevelopmentStage.Beta.GetStringValue().ShouldBe("beta");
		VersionDevelopmentStage.Rc.GetStringValue().ShouldBe("rc");
	}
}
