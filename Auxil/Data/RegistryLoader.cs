using System.Text.Json;
using Auxil.Common;

namespace Auxil.Data;

/// <summary>Does one load of a folder: reads the files in order, collects definitions, references and errors.</summary>
/// <typeparam name="T">The definition type.</typeparam>
internal sealed class RegistryLoader<T>(string folder, RegistryOptions options)
	where T : notnull
{
	private readonly List<RegistryError> _errors = [];
	private readonly Dictionary<Id<T>, T> _definitions = [];
	private readonly Dictionary<Id<T>, RegistryLocation> _firstSeen = [];
	private readonly List<RegistryReference> _references = [];
	private readonly JsonSerializerOptions _json = RegistryJson.CreateOptions(options);

	internal RegistryLoadResult<T> Run()
	{
		Func<T, Id<T>> idOf = RegistryJson.IdReader<T>(_json);

		if (!Directory.Exists(folder))
		{
			_errors.Add(
				new RegistryError(
					new RegistryLocation(DisplayFolder(), 0, 0),
					"the folder does not exist"
				)
			);
		}
		else
		{
			LoadFiles(idOf);
		}

		return _errors.Count > 0
			? new RegistryLoadResult<T>(null, SortedErrors())
			: new RegistryLoadResult<T>(new Registry<T>(_definitions, _references), []);
	}

	private string DisplayFolder() => folder.Replace('\\', '/').TrimEnd('/');

	private List<RegistryError> SortedErrors() =>
		[
			.. _errors
				.OrderBy(error => error.Location.File, StringComparer.Ordinal)
				.ThenBy(error => error.Location.Line)
				.ThenBy(error => error.Location.Column)
				.ThenBy(error => error.Message, StringComparer.Ordinal),
		];

	private void LoadFiles(Func<T, Id<T>> idOf)
	{
		string root = Path.GetFullPath(folder);
		List<string> relativePaths;

		try
		{
			relativePaths =
			[
				.. Directory
					.EnumerateFiles(root, "*.json", SearchOption.AllDirectories)
					.Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
					.Order(StringComparer.Ordinal),
			];
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			_errors.Add(
				new RegistryError(
					new RegistryLocation(DisplayFolder(), 0, 0),
					$"the folder cannot be read: {exception.Message}"
				)
			);

			return;
		}

		foreach (string relativePath in relativePaths)
		{
			LoadFile(Path.Combine(root, relativePath), $"{DisplayFolder()}/{relativePath}", idOf);
		}
	}

	private static byte[] ReadShared(string path)
	{
		using FileStream stream = new(
			path,
			FileMode.Open,
			FileAccess.Read,
			FileShare.ReadWrite | FileShare.Delete
		);
		using MemoryStream buffer = new();
		stream.CopyTo(buffer);

		return buffer.ToArray();
	}

	private void LoadFile(string path, string displayName, Func<T, Id<T>> idOf)
	{
		byte[] raw;

		try
		{
			raw = ReadShared(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			_errors.Add(
				new RegistryError(
					new RegistryLocation(displayName, 0, 0),
					$"the file cannot be read: {exception.Message}"
				)
			);

			return;
		}

		SourceFile file = new(displayName, raw);
		JsonFileScan scan = JsonFileScan.Of(file.Bytes, file.Map);

		foreach (ScanProblem problem in scan.Problems)
		{
			_errors.Add(new RegistryError(file.Locate(problem.Offset), problem.Message));
		}

		foreach (DefinitionSpan span in scan.Definitions)
		{
			LoadDefinition(file, span, idOf);
		}
	}

	private void LoadDefinition(SourceFile file, DefinitionSpan span, Func<T, Id<T>> idOf)
	{
		List<(Type Target, string Key, long Offset)> found = [];
		T? definition;

		try
		{
			using IDisposable recording = IdReferenceRecorder.Start(
				(target, key, offset) => found.Add((target, key, offset))
			);
			definition = JsonSerializer.Deserialize<T>(
				file.Bytes.Span[span.Start..span.End],
				_json
			);
		}
		catch (JsonException exception)
		{
			AddJsonError(file, span, exception);

			return;
		}
		catch (Exception exception)
			when (exception
					is ArgumentException
						or InvalidOperationException
						or FormatException
						or OverflowException
			)
		{
			_errors.Add(
				new RegistryError(
					file.Locate(span.Start),
					$"the definition could not be created: {exception.Message}"
				)
			);

			return;
		}

		if (definition is null)
		{
			_errors.Add(new RegistryError(file.Locate(span.Start), "the definition is null"));

			return;
		}

		Add(file, span, definition, idOf(definition), found);
	}

	private void Add(
		SourceFile file,
		DefinitionSpan span,
		T definition,
		Id<T> id,
		List<(Type Target, string Key, long Offset)> found
	)
	{
		RegistryLocation location = file.Locate(span.Start);

		if (id.IsEmpty)
		{
			_errors.Add(
				new RegistryError(
					location,
					$"a {Id<T>.Kind} needs an \"id\"",
					"Add an \"id\" property with a lower-case key such as \"maren\"."
				)
			);
		}
		else if (_firstSeen.TryGetValue(id, out RegistryLocation first))
		{
			_errors.Add(
				new RegistryError(
					location,
					$"duplicate {Id<T>.Kind} id '{id.Key}'",
					$"First defined in {first}."
				)
			);
		}
		else
		{
			_firstSeen[id] = location;
			_definitions[id] = definition;
			AddReferences(file, span, id, found);
		}
	}

	private void AddReferences(
		SourceFile file,
		DefinitionSpan span,
		Id<T> own,
		List<(Type Target, string Key, long Offset)> found
	)
	{
		foreach ((Type target, string key, long offset) in found)
		{
			if (target != typeof(T) || key != own.Key)
			{
				_references.Add(
					new RegistryReference(target, key, file.Locate(span.Start + offset))
				);
			}
		}
	}

	private void AddJsonError(SourceFile file, DefinitionSpan span, JsonException exception)
	{
		long offset = span.Start;

		if (exception.LineNumber is { } line && exception.BytePositionInLine is { } bytePosition)
		{
			SourceMap sliceMap = new(file.Bytes[span.Start..span.End]);
			offset = file.TokenStartBefore(span.Start + sliceMap.OffsetOf(line, bytePosition));
		}

		JsonFriendlyMessage friendly = JsonFriendlyMessages.Describe(
			exception,
			file,
			offset,
			RegistryJson.Info<T>(_json)
		);
		long shownOffset = friendly.AtDefinitionStart ? span.Start : offset;

		_errors.Add(new RegistryError(file.Locate(shownOffset), friendly.Message, friendly.Hint));
	}
}
