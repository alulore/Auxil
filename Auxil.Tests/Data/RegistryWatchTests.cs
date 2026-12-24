using Auxil.Data;

namespace Auxil.Tests.Data;

/// <summary>Tests for reloading a folder: a good reload swaps the registry, a bad one keeps the old one.</summary>
public sealed class RegistryWatchTests
{
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

	private static readonly RegistryOptions Quiet = new() { Debounce = TimeSpan.FromHours(1) };

	[Fact]
	public void Reload()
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

		using RegistryFolder folder2 = new();
		folder2.Write("a.json", "{ \"id\": \"a\" }");
		List<RegistryLoadResult<RegPlace>> reported = [];
		using RegistryWatcher<RegPlace> watcher2 = Registry<RegPlace>.Watch(
			folder2.Root,
			reported.Add,
			Quiet
		);
		Registry<RegPlace>? before2 = watcher2.Current;

		folder2.Write("b.json", "{ \"id\": \"B\" }");
		RegistryLoadResult<RegPlace> result2 = watcher2.Reload();

		result2.IsSuccess.ShouldBeFalse();
		watcher2.Current.ShouldBeSameAs(before2);
		watcher2.LastResult.ShouldBeSameAs(result2);
		reported.ShouldBe([result2]);
		result2.Errors.Select(error => error.Location.Line).ShouldBe([1]);

		using RegistryFolder folder3 = new();
		folder3.Write("a.json", "{ \"id\": \"a\" }");
		folder3.Write("b.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher3 = Registry<RegPlace>.Watch(
			folder3.Root,
			null,
			Quiet
		);
		watcher3.Current.ShouldBeNull();
		watcher3.LastResult.Errors.Count.ShouldBe(1);

		folder3.Write("b.json", "{ \"id\": \"b\" }");
		watcher3.Reload();

		watcher3.Current?.Ids.Select(id => id.Key).ShouldBe(["a", "b"]);
	}

	[Fact]
	public async Task Watch()
	{
		Should.Throw<DirectoryNotFoundException>(() =>
			Registry<RegPlace>.Watch(
				Path.Combine(Path.GetTempPath(), "auxil-missing-" + Guid.NewGuid().ToString("N"))
			)
		);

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

	private static void TrySetWhen(
		TaskCompletionSource<RegistryLoadResult<RegPlace>> source,
		RegistryLoadResult<RegPlace> result,
		bool condition
	) => _ = condition && source.TrySetResult(result);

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

		using RegistryFolder folder2 = new();
		folder2.Write("a.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher2 = Registry<RegPlace>.Watch(
			folder2.Root,
			null,
			Quiet
		);
		using FileStream mover = new(
			Path.Combine(folder2.Root, "a.json"),
			FileMode.Open,
			FileAccess.Read,
			FileShare.ReadWrite | FileShare.Delete,
			1,
			FileOptions.DeleteOnClose
		);

		RegistryLoadResult<RegPlace> result2 = watcher2.Reload();

		result2.IsSuccess.ShouldBeTrue();
		result2.Registry?.Count.ShouldBe(1);

		using RegistryFolder folder3 = new();
		folder3.Write("a.json", "{ \"id\": \"a\" }");
		using RegistryWatcher<RegPlace> watcher3 = Registry<RegPlace>.Watch(
			folder3.Root,
			null,
			Quiet
		);
		Registry<RegPlace>? before = watcher3.Current;
		using FileStream locked = new(
			Path.Combine(folder3.Root, "a.json"),
			FileMode.Open,
			FileAccess.ReadWrite,
			FileShare.None
		);

		RegistryLoadResult<RegPlace> result3 = watcher3.Reload();

		result3.IsSuccess.ShouldBeFalse();
		result3.Errors[0].Message.ShouldStartWith("the file cannot be read: ");
		watcher3.Current.ShouldBeSameAs(before);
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
