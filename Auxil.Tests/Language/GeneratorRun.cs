using Auxil.Common.Cli;

namespace Auxil.Tests.Language;

/// <summary>Runs <c>tools/language/generate.cs --check</c> as a process.</summary>
internal static class GeneratorRun
{
	private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

	public static async Task<CliResult> CheckAsync() =>
		await new CliCommand()
			.Call("dotnet")
			.SetWorkingDirectory(RepositoryRoot())
			.SetArguments("run", "tools/language/generate.cs", "--", "--check")
			.ExecuteAsync(Timeout, TestContext.Current.CancellationToken);

	private static string RepositoryRoot()
	{
		DirectoryInfo? directory = new(AppContext.BaseDirectory);

		while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Auxil.sln")))
		{
			directory = directory.Parent;
		}

		return directory?.FullName
			?? throw new InvalidOperationException("Auxil.sln not found above the test output.");
	}
}
