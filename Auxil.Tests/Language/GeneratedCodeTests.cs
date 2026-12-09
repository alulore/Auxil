using Auxil.Common.Cli;

namespace Auxil.Tests.Language;

/// <summary>The committed generated files must match what the generator makes from data/cldr.</summary>
public sealed class GeneratedCodeTests
{
	[Fact]
	public async Task GeneratedCodeIsUpToDate()
	{
		CliResult result = await GeneratorRun.CheckAsync();

		result.ExitCode.ShouldBe(0, result.ErrorOutput);
	}
}
