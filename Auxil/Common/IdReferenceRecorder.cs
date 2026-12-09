namespace Auxil.Common;

/// <summary>
/// Lets whoever is reading JSON on this thread learn which ids were read and where, so a loader can
/// check later that they point at something. Nothing is recorded unless a recorder is set.
/// </summary>
internal static class IdReferenceRecorder
{
	[ThreadStatic]
	private static Action<Type, string, long>? _current;

	internal static void Record(Type label, string key, long byteOffset) =>
		_current?.Invoke(label, key, byteOffset);

	internal static IDisposable Start(Action<Type, string, long> onRead)
	{
		Action<Type, string, long>? previous = _current;
		_current = onRead;

		return new Restore(previous);
	}

	private sealed class Restore(Action<Type, string, long>? previous) : IDisposable
	{
		public void Dispose() => _current = previous;
	}
}
