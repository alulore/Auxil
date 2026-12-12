# Command-line processes

Runs external programs and captures what they print. `CliCommand` is a small fluent builder over `System.Diagnostics.Process` in `Auxil.Common.Cli`. Reach for it when you need the output, the exit code and the run time of a command, and optionally each line of output as it arrives.

## Run a command

Build the command with `Call` and `SetArguments`, then run it with `ExecuteAsync` (or `Execute` to block). The result is a `CliResult` with the output, the error output, the exit code and the timing.

```csharp
using Auxil.Common.Cli;

CliResult result = await new CliCommand()
    .Call("dotnet")
    .SetArguments("--version")
    .ExecuteAsync();

Console.WriteLine($"{result.Success} {result.ExitCode} [{result.Output.TrimEnd()}]");
// True 0 [11.0.101]
```

A non-zero exit code is not an exception. Check `Success` (exit code 0) or `ExitCode` yourself:

```csharp
CliResult bad = await new CliCommand().Call("dotnet").SetArguments("nonsense-command").ExecuteAsync();
Console.WriteLine($"{bad.Success} {bad.ExitCode}");
// False 1
```

`CliResult` is a record with these members:

- `ExitCode`, `Success`
- `Output` and `ErrorOutput`: the captured text, one line per line printed.
- `StartTime`, `ExitTime` and `Duration`.

Captured text ends with a newline, and `ErrorOutput` holds a single newline when the program wrote nothing to standard error. Trim it before you compare.

The synchronous version has the same shape:

```csharp
CliResult sync = new CliCommand().Call("dotnet").SetArguments("--list-sdks").Execute();
```

## Arguments

`SetArguments(params string[])` passes each argument separately, so you never quote anything yourself. This is the safe choice for paths and user input. `SetArguments(string)` takes one raw argument string as the shell would see it. Each call replaces the other form.

```csharp
new CliCommand().Call("git").SetArguments("log", "--oneline", "-n", "5");   // separate arguments
new CliCommand().Call("git").SetArguments("log --oneline -n 5");            // one raw string
```

## Working directory and environment

```csharp
CliCommand command = new CliCommand()
    .Call("dotnet")
    .SetArguments("--version")
    .SetWorkingDirectory(Path.GetTempPath())
    .SetEnvironmentVariable("DOTNET_NOLOGO", "1");
```

The other setters are `SetCreateNoWindow` (default `true`), `SetUseShellExecute` (default `false`), `SetRedirectStandardOutput` and `SetRedirectStandardError` (both default `true`). The same values are properties on the command.

## Stream output as it arrives

`OutputReceived` and `ErrorOutputReceived` are raised for every line while the process runs. The full text is still captured in the result.

```csharp
CliCommand streaming = new CliCommand().Call("dotnet").SetArguments("--info");
int lines = 0;
streaming.OutputReceived += (_, e) => { if (lines++ < 2) Console.WriteLine($"> {e.Line}"); };
streaming.ErrorOutputReceived += (_, e) => Console.WriteLine($"! {e.Line}");
await streaming.ExecuteAsync();
// > .NET SDK:
// >  Version:           11.0.101
// ! 
```

The handlers run on a thread-pool thread. The final `! ` line is the end of the error stream: it arrives as an empty line.

## Timeout and cancellation

`ExecuteAsync(timeout, cancellationToken)` takes both. When the timeout passes, the process and its child processes are killed and a `TimeoutException` is thrown. When the token is cancelled, the process is killed and an `OperationCanceledException` is thrown.

```csharp
try
{
    await new CliCommand().Call("dotnet").SetArguments("--info").ExecuteAsync(TimeSpan.FromMilliseconds(1));
}
catch (TimeoutException e)
{
    Console.WriteLine(e.Message);   // The process 'dotnet' did not finish within the configured timeout.
}
```

```csharp
using CancellationTokenSource cts = new(TimeSpan.FromMilliseconds(1));
try { await new CliCommand().Call("dotnet").SetArguments("--info").ExecuteAsync(cancellationToken: cts.Token); }
catch (OperationCanceledException) { /* the process was killed */ }
```

## When the program does not exist

If the executable cannot be found, starting it throws `System.ComponentModel.Win32Exception`.

```csharp
using System.ComponentModel;

try { new CliCommand().Call("no-such-program-xyz").Execute(); }
catch (Win32Exception) { /* not found */ }
```

`Execute` has no timeout. Use `ExecuteAsync` for commands that might hang.
