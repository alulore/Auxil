using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace Auxil.Saves;

/// <summary>
/// Writes text files so that a crash or a power cut halfway never costs you the file, such as a player's save. It
/// writes the new text to a second file first and then swaps the two, and keeps the file before it as a backup.
/// </summary>
/// <remarks>
/// Next to <c>save.json</c> it uses <c>save.json.bak</c> for the backup and <c>save.json.tmp</c> while writing. The
/// text is stored as UTF-8. Don't write the same file from two places at the same time: one of them may throw.
/// </remarks>
/// <example>
/// <code>
/// SafeFile.Write("save.json", saves.ToJson(state));
///
/// SafeFileContent&lt;GameState&gt;? loaded = SafeFile.Read("save.json", text =&gt; saves.FromJson&lt;GameState&gt;(text));
/// GameState game = loaded?.Value ?? new GameState();   // null: there is no save yet
/// </code>
/// </example>
[PublicAPI]
public static class SafeFile
{
	private static readonly UTF8Encoding Utf8 = new(
		encoderShouldEmitUTF8Identifier: false,
		throwOnInvalidBytes: true
	);

	/// <summary>
	/// Writes the text to the file, creating its folder when needed. What was in the file becomes the backup. When
	/// writing fails, such as on a full disk, it throws and the old file is still there.
	/// </summary>
	/// <param name="path">The file.</param>
	/// <param name="text">The new text.</param>
	public static void Write(string path, string text)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path);
		ArgumentNullException.ThrowIfNull(text);

		byte[] bytes = Utf8.GetBytes(text);
		string file = Path.GetFullPath(path);
		string written = WrittenPath(file);
		Directory.CreateDirectory(Path.GetDirectoryName(file) ?? file);

		using (FileStream stream = new(written, FileMode.Create, FileAccess.Write, FileShare.None))
		{
			stream.Write(bytes);
			stream.Flush(flushToDisk: true);
		}

		if (File.Exists(file))
		{
			File.Replace(written, file, BackupPath(file));
		}
		else
		{
			File.Move(written, file);
		}
	}

	/// <summary>
	/// Reads the file, or its backup when the file is missing or damaged. A file counts as damaged when
	/// <paramref name="read" /> throws a <see cref="JsonException" />, <see cref="FormatException" /> or
	/// <see cref="InvalidDataException" />, or when it is not valid UTF-8. Any other exception comes out as it is and
	/// the backup is not used, such as the <see cref="SchemaException" /> for a save made by a newer version.
	/// </summary>
	/// <param name="path">The file.</param>
	/// <param name="read">Turns the text into what you need, and throws when it cannot.</param>
	/// <typeparam name="T">What the file holds.</typeparam>
	/// <returns>What was read, or null when there is no file and no backup.</returns>
	/// <exception cref="InvalidDataException">What is there is damaged: the file, and the backup if there is one.</exception>
	public static SafeFileContent<T>? Read<T>(string path, Func<string, T> read)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path);
		ArgumentNullException.ThrowIfNull(read);

		string file = Path.GetFullPath(path);

		if (TryRead(file, read, out T? value, out Exception? damage))
		{
			return new SafeFileContent<T>(value, IsBackup: false);
		}

		if (TryRead(BackupPath(file), read, out value, out Exception? backupDamage))
		{
			return new SafeFileContent<T>(value, IsBackup: true);
		}

		return (damage ?? backupDamage) is { } cause
			? throw new InvalidDataException(
				$"{file} is damaged and there is no backup that can be read: {cause.Message}",
				cause
			)
			: null;
	}

	/// <summary>Whether there is a file or a backup to read.</summary>
	/// <param name="path">The file.</param>
	public static bool Exists(string path)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(path);

		string file = Path.GetFullPath(path);

		return File.Exists(file) || File.Exists(BackupPath(file));
	}

	/// <summary>
	/// Deletes the file and its backup for good. Use this instead of <see cref="File.Delete" />, or the next read finds
	/// the backup.
	/// </summary>
	/// <param name="path">The file.</param>
	/// <returns>True if there was something to delete.</returns>
	public static bool Delete(string path)
	{
		bool isThere = Exists(path);

		if (isThere)
		{
			string file = Path.GetFullPath(path);
			File.Delete(WrittenPath(file));
			File.Delete(BackupPath(file));
			File.Delete(file);
		}

		return isThere;
	}

	private static string BackupPath(string file) => file + ".bak";

	private static string WrittenPath(string file) => file + ".tmp";

	private static bool TryRead<T>(
		string file,
		Func<string, T> read,
		[MaybeNullWhen(false)] out T value,
		out Exception? damage
	)
	{
		value = default;
		damage = null;

		if (!File.Exists(file))
		{
			return false;
		}

		try
		{
			value = read(File.ReadAllText(file, Utf8));

			return true;
		}
		catch (Exception exception)
			when (exception
					is JsonException
						or FormatException
						or InvalidDataException
						or DecoderFallbackException
			)
		{
			damage = exception;

			return false;
		}
	}
}
