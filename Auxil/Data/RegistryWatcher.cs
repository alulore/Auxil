using Auxil.Utilities;

namespace Auxil.Data;

/// <summary>
/// Keeps a <see cref="Registry{T}" /> up to date with its folder. <see cref="Current" /> is the latest
/// registry that loaded without errors; a reload that has errors never replaces it, so readers always
/// see a complete, valid registry. Make one with <see cref="Registry{T}.Watch" /> and dispose it when done.
/// </summary>
/// <typeparam name="T">The definition type.</typeparam>
[PublicAPI]
public sealed class RegistryWatcher<T> : IDisposable
	where T : notnull
{
	private readonly string _folder;
	private readonly RegistryOptions _options;
	private readonly Action<RegistryLoadResult<T>>? _onReloaded;
	private readonly Lock _reloadLock = new();
	private readonly FileWatcher _watcher;
	private RegistryLoadResult<T> _last;
	private Registry<T>? _current;

	internal RegistryWatcher(
		string folder,
		Action<RegistryLoadResult<T>>? onReloaded,
		RegistryOptions options
	)
	{
		_folder = folder;
		_options = options;
		_onReloaded = onReloaded;
		_watcher = new FileWatcher(folder, new FileWatcherOptions { Debounce = options.Debounce });
		_watcher.Burst += (_, _) => Reload();
		_watcher.Error += (_, _) => Reload();

		lock (_reloadLock)
		{
			_watcher.Start();
			_last = Registry<T>.Load(folder, options);
			Volatile.Write(ref _current, _last.Registry);
		}
	}

	/// <summary>The latest registry that loaded without errors, or null if the first load had errors and no later one has succeeded.</summary>
	public Registry<T>? Current => Volatile.Read(ref _current);

	/// <summary>The result of the most recent load, which holds the errors of a failed one.</summary>
	public RegistryLoadResult<T> LastResult
	{
		get
		{
			lock (_reloadLock)
			{
				return _last;
			}
		}
	}

	/// <summary>
	/// Loads the folder again now, instead of waiting for a change: swaps in the new registry if it has no
	/// errors, keeps the old one if it has, calls the reload callback and returns the result.
	/// </summary>
	public RegistryLoadResult<T> Reload()
	{
		RegistryLoadResult<T> result;

		lock (_reloadLock)
		{
			result = LoadOrFail();
			_last = result;

			if (result.IsSuccess)
			{
				Volatile.Write(ref _current, result.Registry);
			}
		}

		_onReloaded?.Invoke(result);

		return result;
	}

	private RegistryLoadResult<T> LoadOrFail()
	{
		try
		{
			return Registry<T>.Load(_folder, _options);
		}
		catch (Exception exception)
			when (exception
					is IOException
						or UnauthorizedAccessException
						or InvalidOperationException
						or NotSupportedException
			)
		{
			return RegistryLoadResult<T>.Failed(
				new RegistryLocation(_folder.Replace('\\', '/').TrimEnd('/'), 0, 0),
				$"the reload failed: {exception.Message}"
			);
		}
	}

	/// <summary>Stops watching.</summary>
	public void Dispose() => _watcher.Dispose();
}
