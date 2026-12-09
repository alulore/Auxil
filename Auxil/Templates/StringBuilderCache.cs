using System.Text;

namespace Auxil.Templates;

internal static class StringBuilderCache
{
	private const int MAX_KEPT = 4096;

	[ThreadStatic]
	private static StringBuilder? _cached;

	internal static StringBuilder Rent()
	{
		StringBuilder builder = _cached ?? new StringBuilder(256);
		_cached = null;

		return builder.Clear();
	}

	internal static void Return(StringBuilder builder)
	{
		if (builder.Capacity <= MAX_KEPT)
		{
			_cached = builder;
		}
	}
}
