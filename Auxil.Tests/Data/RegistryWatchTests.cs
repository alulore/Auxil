using Auxil.Data;

namespace Auxil.Tests.Data;

/// <summary>Tests for reloading a folder: a good reload swaps the registry, a bad one keeps the old one.</summary>
public sealed class RegistryWatchTests
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

	private static readonly RegistryOptions Quiet = new() { Debounce = TimeSpan.FromHours(1) };

	[Fact]
	public void Reload_GoodChange_SwapsInTheNewRegistry()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			null,
			Quiet
		);
		Registry<RegPlace>? before = watcher.Current;

		folder.Write("b.json", "{ \"id\": \"b\" }");
		RegistryLoadResult<RegPlace> result = watcher.Reload();

		before.ShouldNotBeNull();
		before.Count.ShouldBe(1);
		result.IsSuccess.ShouldBeTrue();
		watcher.Current.ShouldBeSameAs(result.Registry);
		watcher.Current?.Count.ShouldBe(2);
	}

	[Fact]
	public void Reload_BadChange_KeepsTheOldRegistryAndReportsErrors()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		List<RegistryLoadResult<RegPlace>> reported = [];
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			reported.Add,
			Quiet
		);
		Registry<RegPlace>? before = watcher.Current;

		folder.Write("b.json", "{ \"id\": \"B\" }");
		RegistryLoadResult<RegPlace> result = watcher.Reload();

		result.IsSuccess.ShouldBeFalse();
		watcher.Current.ShouldBeSameAs(before);
		watcher.LastResult.ShouldBeSameAs(result);
		reported.ShouldBe([result]);
		result.Errors.Select(error => error.Location.Line).ShouldBe([1]);
	}

	[Fact]
	public void Reload_AfterTheBadFileIsFixed_RecoversTheNewData()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		folder.Write("b.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			null,
			Quiet
		);
		watcher.Current.ShouldBeNull();
		watcher.LastResult.Errors.Count.ShouldBe(1);

		folder.Write("b.json", "{ \"id\": \"b\" }");
		watcher.Reload();

		watcher.Current?.Ids.Select(id => id.Key).ShouldBe(["a", "b"]);
	}

	[Fact]
	public void Watch_FolderThatDoesNotExist_Throws() =>
		Should.Throw<DirectoryNotFoundException>(() =>
			Registry<RegPlace>.Watch(
				Path.Combine(Path.GetTempPath(), "auxil-missing-" + Guid.NewGuid().ToString("N"))
			)
		);

	[Fact]
	public async Task Watch_EditingAFile_ReloadsOnItsOwn()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		TaskCompletionSource<RegistryLoadResult<RegPlace>> reloaded = new(
			TaskCreationOptions.RunContinuationsAsynchronously
		);
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			result => TrySetWhen(reloaded, result, result.Registry?.Count == 2),
			new RegistryOptions { Debounce = TimeSpan.FromMilliseconds(40) }
		);

		folder.Write("sub/b.json", "{ \"id\": \"b\" }");
		RegistryLoadResult<RegPlace> done = await reloaded.Task.WaitAsync(
			Timeout,
			TestContext.Current.CancellationToken
		);

		done.IsSuccess.ShouldBeTrue();
		watcher.Current.ShouldBeSameAs(done.Registry);
	}

	[Fact]
	public async Task Watch_BreakingAFile_ReportsTheErrorAndKeepsTheOldRegistry()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		TaskCompletionSource<RegistryLoadResult<RegPlace>> failed = new(
			TaskCreationOptions.RunContinuationsAsynchronously
		);
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			result =>
				TrySetWhen(
					failed,
					result,
					result.Errors.Any(error =>
						error.Message.StartsWith("invalid JSON", StringComparison.Ordinal)
					)
				),
			new RegistryOptions { Debounce = TimeSpan.FromMilliseconds(40) }
		);
		Registry<RegPlace>? before = watcher.Current;

		folder.Write("a.json", "{ \"id\": ");
		RegistryLoadResult<RegPlace> done = await failed.Task.WaitAsync(
			Timeout,
			TestContext.Current.CancellationToken
		);

		done.Errors[0].Location.Line.ShouldBe(1);
		watcher.Current.ShouldBeSameAs(before);
	}

	private static void TrySetWhen(
		TaskCompletionSource<RegistryLoadResult<RegPlace>> source,
		RegistryLoadResult<RegPlace> result,
		bool condition
	) => _ = condition && source.TrySetResult(result);

	[Fact]
	public async Task Watch_MovingAFolderOut_ReloadsOnItsOwn()
	{
		using RegistryFolder folder = new();
		using RegistryFolder elsewhere = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		TaskCompletionSource<RegistryLoadResult<RegPlace>> added = new(
			TaskCreationOptions.RunContinuationsAsynchronously
		);
		TaskCompletionSource<RegistryLoadResult<RegPlace>> removed = new(
			TaskCreationOptions.RunContinuationsAsynchronously
		);
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			result =>
			{
				TrySetWhen(added, result, result.Registry?.Count == 2);
				TrySetWhen(removed, result, added.Task.IsCompleted && result.Registry?.Count == 1);
			},
			new RegistryOptions { Debounce = TimeSpan.FromMilliseconds(40) }
		);

		folder.Write("sub/b.json", "{ \"id\": \"b\" }");
		await added.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
		Directory.Move(Path.Combine(folder.Root, "sub"), Path.Combine(elsewhere.Root, "moved"));
		RegistryLoadResult<RegPlace> done = await removed.Task.WaitAsync(
			Timeout,
			TestContext.Current.CancellationToken
		);

		done.Registry?.Ids.Select(id => id.Key).ShouldBe(["a"]);
	}

	[Fact]
	public void Reload_FileOpenedForWritingByAnotherProgram_StillReads()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			null,
			Quiet
		);
		using FileStream writer = new(
			Path.Combine(folder.Root, "a.json"),
			FileMode.Open,
			FileAccess.Write,
			FileShare.ReadWrite | FileShare.Delete
		);

		RegistryLoadResult<RegPlace> result = watcher.Reload();

		result.IsSuccess.ShouldBeTrue();
		result.Registry?.Count.ShouldBe(1);
	}

	[Fact]
	public void Reload_FileOpenedWithDeleteAccessByAnotherProgram_StillReads()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			null,
			Quiet
		);
		using FileStream mover = new(
			Path.Combine(folder.Root, "a.json"),
			FileMode.Open,
			FileAccess.Read,
			FileShare.ReadWrite | FileShare.Delete,
			1,
			FileOptions.DeleteOnClose
		);

		RegistryLoadResult<RegPlace> result = watcher.Reload();

		result.IsSuccess.ShouldBeTrue();
		result.Registry?.Count.ShouldBe(1);
	}

	[Fact]
	public void Reload_UnreadableFile_KeepsTheOldRegistry()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(
			folder.Root,
			null,
			Quiet
		);
		Registry<RegPlace>? before = watcher.Current;
		using FileStream locked = new(
			Path.Combine(folder.Root, "a.json"),
			FileMode.Open,
			FileAccess.ReadWrite,
			FileShare.None
		);

		RegistryLoadResult<RegPlace> result = watcher.Reload();

		result.IsSuccess.ShouldBeFalse();
		watcher.Current.ShouldBeSameAs(before);
		before.ShouldNotBeNull();
	}

	[Fact]
	public void Reload_FolderDeleted_ReportsItAndKeepsTheOldRegistry()
	{
		using RegistryFolder folder = new();
		folder.Write("sub/a.json", "{ \"id\": \"a\" }");
		string watched = Path.Combine(folder.Root, "sub");
		using RegistryWatcher<RegPlace> watcher = Registry<RegPlace>.Watch(watched, null, Quiet);
		Registry<RegPlace>? before = watcher.Current;

		Directory.Delete(watched, true);
		RegistryLoadResult<RegPlace> result = watcher.Reload();

		result.Errors.Select(error => error.Message).ShouldBe(["the folder does not exist"]);
		watcher.Current.ShouldBeSameAs(before);
		before.ShouldNotBeNull();
	}
}
