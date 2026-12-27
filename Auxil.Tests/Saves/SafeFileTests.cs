using System.Text.Json;
using Auxil.Saves;

namespace Auxil.Tests.Saves;

/// <summary>Tests for files that survive a crash halfway: the swap, the backup and what counts as damaged.</summary>
public sealed class SafeFileTests : IDisposable
{
	private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("auxil-safe-file-");
	private readonly string _path;

	public SafeFileTests()
	{
		_path = Path.Combine(_root.FullName, "slots", "save.json");
	}

	public void Dispose() => _root.Delete(recursive: true);

	[Fact]
	public void WriteReadDelete()
	{
		SafeFile.Read(_path, Number).ShouldBeNull();
		SafeFile.Exists(_path).ShouldBeFalse();
		SafeFile.Delete(_path).ShouldBeFalse();

		SafeFile.Write(_path, "1");
		SafeFile.Read(_path, Number).ShouldBe(new SafeFileContent<int>(1, IsBackup: false));
		SafeFile.Write(_path, "2");
		SafeFile.Write(_path, "3");

		SafeFile.Read(_path, Number).ShouldBe(new SafeFileContent<int>(3, IsBackup: false));
		Files().ShouldBe(["save.json=3", "save.json.bak=2"]);

		File.WriteAllText(_path + ".tmp", "left by a crash");
		SafeFile.Delete(_path).ShouldBeTrue();
		Files().ShouldBeEmpty();
	}

	[Fact]
	public void DamagedOrMissingFile_ReadsTheBackup() =>
		Cases.Each(
			(byte[] damaged) =>
			{
				SafeFile.Write(_path, "\"old\"");
				SafeFile.Write(_path, "\"new\"");
				File.WriteAllBytes(_path, damaged);

				SafeFile
					.Read(_path, Text)
					.ShouldBe(new SafeFileContent<string>("old", IsBackup: true));

				File.Delete(_path);
				SafeFile.Exists(_path).ShouldBeTrue();
				SafeFile
					.Read(_path, Text)
					.ShouldBe(new SafeFileContent<string>("old", IsBackup: true));

				SafeFile.Write(_path, "\"next\"");
				SafeFile
					.Read(_path, Text)
					.ShouldBe(new SafeFileContent<string>("next", IsBackup: false));
			},
			[
				[],
				[0, 0, 0, 0],
				"\"ne"u8.ToArray(),
				[(byte)'"', 0xFF, (byte)'"'],
			]
		);

	[Fact]
	public void BothDamaged_Throws()
	{
		SafeFile.Write(_path, "one");
		Should
			.Throw<InvalidDataException>(() => SafeFile.Read(_path, Number))
			.Message.ShouldContain(_path);

		SafeFile.Write(_path, "two");
		Should.Throw<InvalidDataException>(() => SafeFile.Read(_path, Number));

		File.Delete(_path);
		Should.Throw<InvalidDataException>(() => SafeFile.Read(_path, Number));
	}

	[Fact]
	public void SaveFromANewerVersion_IsNotReplacedByTheBackup()
	{
		SafeFile.Write(_path, new SchemaAdapter("save", 1).ToJson(new { Gold = 1 }));
		SafeFile.Write(_path, """{"schema":"save","version":2,"Gold":2}""");

		Should.Throw<SchemaException>(() =>
			SafeFile.Read(_path, text => new SchemaAdapter("save", 1).FromJson<JsonElement>(text))
		);
	}

	[Fact]
	public void WriteThatFails_LeavesTheOldFile()
	{
		SafeFile.Write(_path, "1");
		Directory.CreateDirectory(_path + ".tmp");

		Should.Throw<UnauthorizedAccessException>(() => SafeFile.Write(_path, "2"));
		Should.Throw<ArgumentException>(() => SafeFile.Write(_path, "\uD800"));

		Files().ShouldBe(["save.json=1"]);
	}

	private static int Number(string text) => JsonSerializer.Deserialize<int>(text);

	private static string Text(string text) =>
		JsonSerializer.Deserialize<string>(text).ShouldNotBeNull();

	private string[] Files() =>
		[
			.. Directory
				.GetFiles(Path.Combine(_root.FullName, "slots"))
				.Order(StringComparer.Ordinal)
				.Select(file => $"{Path.GetFileName(file)}={File.ReadAllText(file)}"),
		];
}
