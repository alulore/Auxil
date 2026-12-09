using System.Text.Json;

namespace Auxil.Data;

/// <summary>Turns System.Text.Json exceptions into short messages and offsets in a file.</summary>
internal static class JsonMessages
{
	private static readonly string[] Suffixes = [" Path:", " LineNumber:"];

	internal static string Clean(JsonException exception)
	{
		string message = exception.Message;

		foreach (string suffix in Suffixes)
		{
			int cut = message.IndexOf(suffix, StringComparison.Ordinal);
			message = cut < 0 ? message : message[..cut];
		}

		message = message.TrimEnd().TrimEnd('.');

		return exception.Path is null or "$" ? message : $"{message} (at {exception.Path})";
	}
}
