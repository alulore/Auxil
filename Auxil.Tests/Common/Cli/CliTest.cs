using Auxil.Common.Cli;
using JetBrains.Annotations;

namespace Auxil.Tests.Common.Cli;

[TestSubject(typeof(CliCommand))]
public sealed class CliTest
{
	private static string ShellFlag => OperatingSystem.IsWindows() ? "/c" : "-c";

	[Fact]
	public void Execute_ReturnsZeroExitCodeForSuccessfulCommand()
	{
		CliResult result = Echo("hello").Execute();

		result.ExitCode.ShouldBe(0);
		result.Success.ShouldBeTrue();
		result.Output.ShouldNotBeEmpty();
	}

	[Fact]
	public void Execute_ReturnsNonZeroExitCodeForFailingCommand()
	{
		CliResult result = Shell().SetArguments([ShellFlag, "exit 3"]).Execute();

		result.ExitCode.ShouldBe(3);
		result.Success.ShouldBeFalse();
	}

	[Fact]
	public async Task ExecuteAsync_ReturnsSameResultsAsSync()
	{
		CliResult sync = await Task.Run(
			() => Echo("hello").Execute(),
			TestContext.Current.CancellationToken
		);
		CliResult async = await Echo("hello")
			.ExecuteAsync(cancellationToken: TestContext.Current.CancellationToken);

		async.ExitCode.ShouldBe(sync.ExitCode);
		async.Output.ShouldBe(sync.Output);
		async.ErrorOutput.ShouldBe(sync.ErrorOutput);
		async.Output.ShouldBe("hello\n");
	}

	[Fact]
	public void Execute_CapturesErrorOutput()
	{
		CliResult result = EchoToError("oops").Execute();

		result.ErrorOutput.ShouldContain("oops");
	}

	[Fact]
	public void Execute_RaisesOutputEvent()
	{
		CliCommand cli = Echo("hello");

		List<string> lines = [];
		cli.OutputReceived += (_, e) => lines.Add(e.Line);

		cli.Execute();

		lines.ShouldContain(line => line.Contains("hello", StringComparison.Ordinal));
	}

	[Fact]
	public void Execute_RaisesErrorEvent()
	{
		CliCommand cli = EchoToError("oops");

		List<string> lines = [];
		cli.ErrorOutputReceived += (_, e) => lines.Add(e.Line);

		cli.Execute();

		lines.ShouldContain(line => line.Contains("oops", StringComparison.Ordinal));
	}

	[Fact]
	public void Execute_CapturesEachLineOnceWithNoEmptyLineForTheEndOfAStream()
	{
		CliResult result = Echo("hello").Execute();

		result.Output.ShouldBe("hello\n");
		result.ErrorOutput.ShouldBeEmpty();
	}

	[Fact]
	public void Execute_RaisesEventsOnlyForLinesTheProcessWrote()
	{
		CliCommand cli = Echo("hello");
		List<string> lines = [];
		List<string> errorLines = [];
		cli.OutputReceived += (_, e) => lines.Add(e.Line);
		cli.ErrorOutputReceived += (_, e) => errorLines.Add(e.Line);

		cli.Execute();

		lines.ShouldBe(["hello"]);
		errorLines.ShouldBeEmpty();
	}

	[Fact]
	public void SetArguments_WithQuotedArgumentPreservesSpaces()
	{
		CliResult result = Echo("hello world").Execute();

		result.ExitCode.ShouldBe(0);
		result.Output.ShouldContain("hello world");
	}

	[Fact]
	public void SetArguments_EachOverloadReplacesWhatTheOtherOneSet()
	{
		CliResult rawThenList = Shell()
			.SetArguments($"{ShellFlag} \"exit 3\"")
			.SetArguments([ShellFlag, "echo yes"])
			.Execute();
		CliResult listThenRaw = Shell()
			.SetArguments([ShellFlag, "exit 3"])
			.SetArguments($"{ShellFlag} \"echo yes\"")
			.Execute();

		rawThenList.ExitCode.ShouldBe(0);
		listThenRaw.ExitCode.ShouldBe(0);
		rawThenList.Output.ShouldBe("yes\n");
		listThenRaw.Output.ShouldBe("yes\n");
	}

	[Fact]
	public void SetWorkingDirectory_IsApplied()
	{
		string directory = Path.Combine(Path.GetTempPath(), $"auxil-cwd-{Guid.NewGuid():N}");
		Directory.CreateDirectory(directory);

		try
		{
			CliResult result = PrintWorkingDirectory().SetWorkingDirectory(directory).Execute();

			result.ExitCode.ShouldBe(0);
			result.Output.Trim().ShouldEndWith(Path.GetFileName(directory));
		}
		finally
		{
			Directory.Delete(directory);
		}
	}

	[Fact]
	public void SetEnvironmentVariable_IsPassedToProcess()
	{
		CliResult result = PrintVariable("UPHORIC_TEST_VAR")
			.SetEnvironmentVariable("UPHORIC_TEST_VAR", "hello")
			.Execute();

		result.ExitCode.ShouldBe(0);
		result.Output.ShouldContain("hello");
	}

	[Fact]
	public async Task ExecuteAsync_ThrowsTimeoutExceptionWhenProcessExceedsTimeout() =>
		await Should.ThrowAsync<TimeoutException>(() =>
			LongRunning()
				.ExecuteAsync(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken)
		);

	[Fact]
	public async Task ExecuteAsync_ThrowsOperationCanceledExceptionWhenCancelled()
	{
		using CancellationTokenSource cancellation =
			CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		await cancellation.CancelAsync();

		await Should.ThrowAsync<OperationCanceledException>(() =>
			LongRunning().ExecuteAsync(TimeSpan.FromSeconds(10), cancellation.Token)
		);
	}

	private static CliCommand Shell() =>
		new CliCommand().Call(OperatingSystem.IsWindows() ? "cmd" : "sh");

	private static CliCommand Echo(string text) =>
		OperatingSystem.IsWindows()
			? new CliCommand().Call("cmd").SetArguments("/c", "echo", text)
			: new CliCommand().Call("echo").SetArguments(text);

	private static CliCommand EchoToError(string text) =>
		OperatingSystem.IsWindows()
			? new CliCommand().Call("cmd").SetArguments("/c", $"echo {text} 1>&2")
			: new CliCommand().Call("sh").SetArguments("-c", $"echo {text} >&2");

	private static CliCommand PrintWorkingDirectory() =>
		OperatingSystem.IsWindows()
			? new CliCommand().Call("cmd").SetArguments("/c", "cd")
			: new CliCommand().Call("pwd");

	private static CliCommand PrintVariable(string name) =>
		OperatingSystem.IsWindows()
			? new CliCommand().Call("cmd").SetArguments("/c", "echo", $"%{name}%")
			: new CliCommand().Call("sh").SetArguments("-c", $"echo \"${name}\"");

	private static CliCommand LongRunning() =>
		OperatingSystem.IsWindows()
			? new CliCommand().Call("ping").SetArguments("-n", "5", "127.0.0.1")
			: new CliCommand().Call("sleep").SetArguments("5");
}
