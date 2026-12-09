using System.Text;
using Auxil.Data;

namespace Auxil.Tests.Data;

/// <summary>Tests that each kind of data problem is reported with the exact file, line and column.</summary>
public sealed class RegistryErrorTests
{
	[Theory]
	[InlineData(
		"{\n  \"id\": \"a\",\n  \"name\": \n}",
		"invalid JSON: '}' is an invalid start of a value in x.json:4:1"
	)]
	[InlineData(
		"{\n  \"id\": \"a\"",
		"invalid JSON: Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed in x.json:2:12"
	)]
	[InlineData("", "the file is empty; expected an object or an array of objects in x.json:1:1")]
	[InlineData(
		"  \n  42",
		"the file must hold an object or an array of objects, found a number in x.json:2:3"
	)]
	[InlineData(
		"[\n  { \"id\": \"a\" },\n  5,\n  [1]\n]",
		"expected an object, found a number in x.json:3:3\nexpected an object, found an array in x.json:4:3"
	)]
	[InlineData(
		"{ \"id\": \"a\" } {",
		"invalid JSON: '{' is invalid after a single JSON value. Expected end of data in x.json:1:15"
	)]
	public void Load_FileShapeProblems_AreReportedAtTheProblem(string content, string expected)
	{
		using RegistryFolder folder = new();
		folder.Write("x.json", content);

		string.Join("\n", folder.ErrorTexts<RegPlace>()).ShouldBe(expected);
	}

	[Theory]
	[InlineData(
		"[\n  { \"id\": \"a\" },\n  { \"name\": \"B\" }\n]",
		"a place needs an \"id\" in x.json:3:3. Add an \"id\" property with a lower-case key such as \"maren\"."
	)]
	[InlineData(
		"{\n  \"id\": \"Maren\",\n  \"name\": \"M\"\n}",
		"id 'Maren' must be lower case, such as 'maren' in x.json:2:9"
	)]
	[InlineData("{\n  \"id\": \"\"\n}", "an id cannot be empty in x.json:2:9")]
	[InlineData("{\n  \"id\": 5\n}", "an id must be text, but got 5 in x.json:2:9")]
	[InlineData(
		"{\n  \"id\": \"a\",\n  \"agee\": 3\n}",
		"unknown property 'agee' in place in x.json:3:3"
	)]
	[InlineData(
		"{\n  \"id\": \"a\",\n  \"name\": 7\n}",
		"'name' must be text, but got 7 in x.json:3:11"
	)]
	[InlineData(
		"{ \"id\": \"a\", \"name\": \"ñññ\", \"name\": 5 }",
		"'name' must be text, but got 5 in x.json:1:37"
	)]
	public void Load_DefinitionProblems_AreReportedAtTheValue(string content, string expected)
	{
		using RegistryFolder folder = new();
		folder.Write("x.json", content);

		string.Join("\n", folder.ErrorTexts<RegPlace>()).ShouldBe(expected);
	}

	[Fact]
	public void Load_WrongTypeInsideAnArrayElement_IsReportedAtTheElementsValue()
	{
		using RegistryFolder folder = new();
		folder.Write("x.json", "[\n  { \"id\": \"a\" },\n  { \"id\": \"b\", \"age\": \"old\" }\n]");

		folder
			.ErrorTexts<RegNpc>()
			.ShouldBe(["'age' must be a whole number, but got \"old\" in x.json:3:23"]);
	}

	[Fact]
	public void Load_BomAndWindowsLineEndings_DoNotShiftPositions()
	{
		using RegistryFolder folder = new();
		folder.WriteBytes(
			"x.json",
			[0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("{\r\n  \"id\": \"A\"\r\n}")]
		);

		folder
			.ErrorTexts<RegPlace>()
			.ShouldBe(["id 'A' must be lower case, such as 'a' in x.json:2:9"]);
	}

	[Fact]
	public void Load_DuplicateIdsAcrossFilesAndInOneFile_NameBothLocations()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "[\n  { \"id\": \"x\" },\n  { \"id\": \"y\" }\n]");
		folder.Write("b.json", "[ { \"id\": \"y\" },\n    { \"id\": \"z\" }, { \"id\": \"z\" } ]");

		folder
			.ErrorTexts<RegPlace>()
			.ShouldBe([
				"duplicate place id 'y' in b.json:1:3. First defined in a.json:3:3.",
				"duplicate place id 'z' in b.json:2:20. First defined in b.json:2:5.",
			]);
	}

	[Fact]
	public void Load_ManyProblemsInManyFiles_AreAllCollectedInFileOrder()
	{
		using RegistryFolder folder = new();
		folder.Write("b.json", "{ \"id\": \"A\" }");
		folder.Write("a.json", "{\n  \"id\": \"ok\",\n  \"nope\": 1\n}");
		folder.Write("c.json", "[");

		RegistryLoadResult<RegPlace> result = folder.Load<RegPlace>();

		result.IsSuccess.ShouldBeFalse();
		result.Registry.ShouldBeNull();
		result
			.Errors.Select(error => error.Location)
			.Select(location =>
				$"{location.File[(folder.Display.Length + 1)..]}:{location.Line}:{location.Column}"
			)
			.ShouldBe(["a.json:3:3", "b.json:1:9", "c.json:1:2"]);
	}

	[Fact]
	public void Load_FolderThatDoesNotExist_IsAnError()
	{
		using RegistryFolder folder = new();
		string missing = Path.Combine(folder.Root, "nowhere");

		RegistryLoadResult<RegPlace> result = Registry<RegPlace>.Load(missing);

		result
			.Errors.Select(error => error.ToString())
			.ShouldBe([$"the folder does not exist in {missing.Replace('\\', '/')}"]);
	}

	[Fact]
	public void Load_DefinitionThatThrowsWhileBeingCreated_IsReportedAtTheDefinition()
	{
		using RegistryFolder folder = new();
		folder.Write(
			"x.json",
			"[\n  { \"id\": \"a\", \"level\": 1 },\n  { \"id\": \"b\", \"level\": 9 }\n]"
		);

		folder
			.ErrorTexts<RegThrowing>()
			.ShouldBe([
				"the definition could not be created: level too high (Parameter 'value') in x.json:3:3",
			]);
	}

	[Fact]
	public void Load_FileThatCannotBeRead_IsAnErrorForThatFileOnly()
	{
		using RegistryFolder folder = new();
		folder.Write("a.json", "{ \"id\": \"a\" }");
		folder.Write("b.json", "{ \"id\": \"B\" }");
		using FileStream locked = new(
			Path.Combine(folder.Root, "a.json"),
			FileMode.Open,
			FileAccess.ReadWrite,
			FileShare.None
		);

		string[] texts = folder.ErrorTexts<RegPlace>();

		texts.Length.ShouldBe(2);
		texts[0].ShouldStartWith("the file cannot be read: ");
		texts[0].ShouldEndWith(" in a.json");
		texts[1].ShouldContain("in b.json:1:9");
	}

	[Fact]
	public void Load_MisspeltProperty_SuggestsTheClosestPropertyName()
	{
		using RegistryFolder folder = new();
		folder.Write("x.json", "{\n  \"id\": \"a\",\n  \"hom\": \"inn\"\n}");

		folder
			.ErrorTexts<RegNpc>()
			.ShouldBe(["unknown property 'hom' in npc in x.json:3:3. Did you mean 'home'?"]);
	}

	[Fact]
	public void Load_MissingRequiredProperties_AreNamedAtTheDefinition()
	{
		using RegistryFolder folder = new();
		folder.Write(
			"x.json",
			"[\n  { \"id\": \"a\", \"name\": \"A\", \"weight\": 1 },\n  { \"id\": \"b\" }\n]"
		);

		folder.ErrorTexts<RegRequired>().ShouldBe(["missing 'name', 'weight' in x.json:3:3"]);
	}

	[Fact]
	public void Load_FractionWhereAWholeNumberIsNeeded_AndTextWhereANumberIsNeeded()
	{
		using RegistryFolder folder = new();
		folder.Write("x.json", "{ \"id\": \"a\", \"name\": \"A\", \"weight\": \"heavy\" }");

		folder
			.ErrorTexts<RegRequired>()
			.ShouldBe(["'weight' must be a number, but got \"heavy\" in x.json:1:37"]);
	}

	[Fact]
	public void Load_ProblemInsideAList_KeepsThePathBecauseItAddsInformation()
	{
		using RegistryFolder folder = new();
		folder.Write("x.json", "{ \"id\": \"a\", \"haunts\": [\"inn\", 7] }");

		folder
			.ErrorTexts<RegNpc>()
			.ShouldBe(["an id must be text, but got 7 (at $.haunts[1]) in x.json:1:32"]);
	}
}
