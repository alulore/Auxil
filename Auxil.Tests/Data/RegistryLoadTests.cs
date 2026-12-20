using Auxil.Common;
using Auxil.Data;

namespace Auxil.Tests.Data;

/// <summary>Tests for loading definitions from a folder: formats, order, lookup and options.</summary>
public sealed class RegistryLoadTests
{
	private static Id<RegPlace> Place(string key) => Id<RegPlace>.Parse(key);

	[Fact]
	public void Load_SingleObjectsAndArraysInSubfolders_GivesOneOrderedRegistry()
	{
		using RegistryFolder folder = new();
		folder.Write("places/market.json", "{ \"id\": \"market\", \"name\": \"Market\" }");
		folder.Write(
			"places/more/many.json",
			"[ { \"id\": \"inn\", \"name\": \"The Inn\" }, { \"id\": \"base/docks\", \"name\": \"Docks\" } ]"
		);
		folder.Write("notes.txt", "not a definition");

		RegistryLoadResult<RegPlace> result = folder.Load<RegPlace>();

		result.IsSuccess.ShouldBeTrue();
		result.Registry.Count.ShouldBe(3);
		result.Registry.Ids.Select(id => id.Key).ShouldBe(["base/docks", "inn", "market"]);
		result.Registry.All.Select(place => place.Name).ShouldBe(["Docks", "The Inn", "Market"]);
		result.Errors.ShouldBeEmpty();
		result.ToString().ShouldBe("ok");
	}

	[Fact]
	public void Lookup_GetTryGetContains_WorkByIdAndKey()
	{
		using RegistryFolder folder = new();
		folder.Write("p.json", "[ { \"id\": \"market\", \"name\": \"Market\" } ]");
		Registry<RegPlace>? registry = folder.Load<RegPlace>().Registry;

		registry.ShouldNotBeNull();
		registry.Get(Place("market")).Name.ShouldBe("Market");
		registry.TryGet(Place("market"), out RegPlace? found).ShouldBeTrue();
		found?.Name.ShouldBe("Market");
		registry.TryGet(Place("inn"), out RegPlace? missing).ShouldBeFalse();
		missing.ShouldBeNull();
		registry.Contains(Place("market")).ShouldBeTrue();
		registry.Contains(default).ShouldBeFalse();
		registry.ContainsKey("market").ShouldBeTrue();
		registry.ContainsKey("Market").ShouldBeFalse();
		registry.Kind.ShouldBe("place");
	}

	[Fact]
	public void Get_UnknownId_ThrowsWithASuggestion()
	{
		using RegistryFolder folder = new();
		folder.Write("p.json", "[ { \"id\": \"market\" }, { \"id\": \"inn\" } ]");
		Registry<RegPlace>? registry = folder.Load<RegPlace>().Registry;

		registry.ShouldNotBeNull();
		Should
			.Throw<KeyNotFoundException>(() => registry.Get(Place("markt")))
			.Message.ShouldBe("There is no place 'markt'. Did you mean 'market'?");
		string withoutSuggestion = Should
			.Throw<KeyNotFoundException>(() => registry.Get(Place("zzzzzz")))
			.Message;

		withoutSuggestion.ShouldContain("'zzzzzz'");
		withoutSuggestion.ShouldNotContain("Did you mean");
	}

	[Fact]
	public void Load_EmptyFolder_GivesAnEmptyRegistry()
	{
		using RegistryFolder folder = new();

		RegistryLoadResult<RegPlace> result = folder.Load<RegPlace>();

		result.IsSuccess.ShouldBeTrue();
		result.Registry.Count.ShouldBe(0);
	}

	[Fact]
	public void Load_ReadsCamelCaseCaseInsensitiveNamesCommentsTrailingCommasAndBom()
	{
		using RegistryFolder folder = new();
		folder.WriteBytes(
			"n.json",
			[
				0xEF,
				0xBB,
				0xBF,
				.. System.Text.Encoding.UTF8.GetBytes(
					"{\n  // the baker\n  \"ID\": \"maren\",\n  \"name\": \"Maren\",\n  \"haunts\": [\"market\",],\n}"
				),
			]
		);

		RegNpc? npc = folder.Load<RegNpc>().Registry?.Get(Id<RegNpc>.Parse("maren"));

		npc.ShouldNotBeNull();
		npc.Name.ShouldBe("Maren");
		npc.Haunts.ShouldBe([Place("market")]);
	}

	[Fact]
	public void Load_UnknownPropertyAllowedByOption_IsIgnored()
	{
		using RegistryFolder folder = new();
		folder.Write("p.json", "{ \"id\": \"market\", \"colour\": \"red\" }");

		RegistryLoadResult<RegPlace> result = folder.Load<RegPlace>(
			new RegistryOptions { AllowUnknownProperties = true }
		);

		result.IsSuccess.ShouldBeTrue();
	}

	[Fact]
	public void Load_TypeWithoutAnIdProperty_Throws()
	{
		using RegistryFolder folder = new();

		Should
			.Throw<InvalidOperationException>(() => folder.Load<RegNoId>())
			.Message.ShouldContain("needs a readable property named 'id' of type Id<RegNoId>");
	}

	[Fact]
	public void Load_FilesAreReadInOrdinalPathOrder_SoSubfolderFilesCanComeBeforeLaterRootFiles()
	{
		using RegistryFolder folder = new();
		folder.Write("z.json", "{ \"id\": \"x\", \"name\": \"second\" }");
		folder.Write("a/b.json", "{ \"id\": \"x\", \"name\": \"first\" }");

		folder
			.ErrorTexts<RegPlace>()
			.ShouldBe(["duplicate place id 'x' in z.json:1:1. First defined in a/b.json:1:1."]);
	}
}
