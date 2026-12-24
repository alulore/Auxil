using Auxil.Common;
using Auxil.Utilities;
using JetBrains.Annotations;

namespace Auxil.Tests.Utilities;

[TestSubject(typeof(EnumUtility<>))]
public sealed class EnumUtilityTest
{
	[Fact]
	public void GetValueNames()
	{
		EnumUtility<VersionDevelopmentStage>
			.GetValueNames([VersionDevelopmentStage.Alpha, VersionDevelopmentStage.Final])
			.ShouldBe(new[] { "None", "PreAlpha", "Beta", "Rc" });

		List<VersionDevelopmentStage> all = [.. Enum.GetValues<VersionDevelopmentStage>()];

		EnumUtility<VersionDevelopmentStage>.GetValueNames(all).ShouldBeEmpty();
	}
}
