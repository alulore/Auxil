using System.Text.Json;

namespace Auxil.Data;

/// <summary>Turns System.Text.Json exceptions into short messages and offsets in a file.</summary>
internal static class JsonMessages
{
	private static readonly string[] Suffixes = [" Path:", " LineNumber:"];

	internal static string Clean(JsonException exception, bool withPath = true)
	{
		string message = exception.Message;

		foreach (string suffix in Suffixes)
		{
			int cut = message.IndexOf(suffix, StringComparison.Ordinal);
			message = cut < 0 ? message : message[..cut];
		}

		message = message.TrimEnd().TrimEnd('.');

		return
			!withPath
			|| exception.Path is null
			|| !exception.Path.Contains('[', StringComparison.Ordinal)
			? message
			: $"{message} (at {exception.Path})";
	}
}
