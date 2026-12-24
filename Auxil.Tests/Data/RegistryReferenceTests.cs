using Auxil.Data;

namespace Auxil.Tests.Data;

/// <summary>Tests for checking ids that point at other registries, with positions and suggestions.</summary>
public sealed class RegistryReferenceTests
{
	private const string PLACES =
		"[\n  { \"id\": \"market\" },\n  { \"id\": \"inn\" },\n  { \"id\": \"docks\" }\n]";

	private static RegistrySet SetOf(RegistryFolder places, RegistryFolder npcs)
	{
		Registry<RegPlace>? placeRegistry = places.Load<RegPlace>().Registry;
		Registry<RegNpc>? npcRegistry = npcs.Load<RegNpc>().Registry;

		placeRegistry.ShouldNotBeNull();
		npcRegistry.ShouldNotBeNull();

		return new RegistrySet(placeRegistry, npcRegistry);
	}

	private static string[] Texts(RegistrySet set, string prefix) =>
		[
			.. set.Validate()
				.Select(error => error.ToString().Replace(prefix, "", StringComparison.Ordinal)),
		];

	[Fact]
	public void Validate()
	{
		using RegistryFolder places = new();
		using RegistryFolder npcs = new();
		places.Write("p.json", PLACES);
		npcs.Write(
			"maren.json",
			"{ \"id\": \"maren\", \"home\": \"market\", \"haunts\": [\"inn\", \"docks\"], \"trust\": { \"tomas\": 2, \"maren\": 1 }, \"belongings\": { \"stall\": \"market\" } }"
		);
		npcs.Write("tomas.json", "{ \"id\": \"tomas\" }");

		SetOf(places, npcs).Validate().ShouldBeEmpty();

		using RegistryFolder places2 = new();
		using RegistryFolder npcs2 = new();
		places2.Write("p.json", PLACES);
		npcs2.Write(
			"maren.json",
			"{\n  \"id\": \"maren\",\n  \"home\": \"markt\",\n  \"haunts\": [\"inn\", \"dokcs\"],\n  \"trust\": { \"tomaz\": 2 },\n  \"belongings\": {\n    \"stall\": \"zzzzzzzz\"\n  }\n}"
		);
		npcs2.Write("tomas.json", "{ \"id\": \"tomas\" }");

		Texts(SetOf(places2, npcs2), npcs2.Display + "/")
			.ShouldBe([
				"unknown place 'markt' in maren.json:3:11. Did you mean 'market'?",
				"unknown place 'dokcs' in maren.json:4:21. Did you mean 'docks'?",
				"unknown npc 'tomaz' in maren.json:5:14. Did you mean 'tomas'?",
				"unknown place 'zzzzzzzz' in maren.json:7:14",
			]);

		using RegistryFolder places3 = new();
		using RegistryFolder npcs3 = new();
		places3.Write("p.json", PLACES);
		npcs3.Write("maren.json", "{ \"id\": \"maren\", \"home\": \"market\" }");
		Registry<RegNpc>? npcRegistry = npcs3.Load<RegNpc>().Registry;
		npcRegistry.ShouldNotBeNull();

		new RegistrySet(npcRegistry)
			.Validate()
			.Select(error => error.Hint)
			.ShouldBe(["This set has no registry of place definitions."]);
	}

	[Fact]
	public void Validate_ErrorsInDifferentFiles_FollowFileOrder()
	{
		using RegistryFolder places = new();
		using RegistryFolder npcs = new();
		places.Write("p.json", PLACES);
		npcs.Write("b.json", "{ \"id\": \"b\", \"home\": \"inn2\" }");
		npcs.Write("a.json", "{ \"id\": \"a\", \"home\": \"inn1\" }");

		Texts(SetOf(places, npcs), npcs.Display + "/")
			.ShouldBe([
				"unknown place 'inn1' in a.json:1:22. Did you mean 'inn'?",
				"unknown place 'inn2' in b.json:1:22. Did you mean 'inn'?",
			]);
	}

	[Fact]
	public void Set_GetReturnsTheRegistryForAType_AndTwoRegistriesOfOneTypeAreRejected()
	{
		using RegistryFolder places = new();
		places.Write("p.json", PLACES);
		Registry<RegPlace>? registry = places.Load<RegPlace>().Registry;
		registry.ShouldNotBeNull();
		RegistrySet set = new(registry);

		set.Get<RegPlace>().ShouldBeSameAs(registry);
		Should.Throw<KeyNotFoundException>(() => set.Get<RegNpc>());
		Should.Throw<ArgumentException>(() => new RegistrySet(registry, registry));
	}

	[Fact]
	public void References_ListEveryIdOfAnotherDefinitionButNotTheDefinitionsOwnId()
	{
		using RegistryFolder npcs = new();
		npcs.Write(
			"m.json",
			"{ \"id\": \"maren\", \"home\": \"market\", \"trust\": { \"tomas\": 1 } }"
		);

		Registry<RegNpc>? registry = npcs.Load<RegNpc>().Registry;

		registry.ShouldNotBeNull();
		registry
			.References.Select(reference =>
				$"{reference.Target.Name}:{reference.Key}:{reference.Location.Column}"
			)
			.ShouldBe(["RegPlace:market:26", "RegNpc:tomas:47"]);
	}
}
