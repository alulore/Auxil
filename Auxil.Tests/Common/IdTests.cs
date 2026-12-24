using System.Text.Json;
using Auxil.Common;
using Auxil.Randomness;
using Auxil.Utilities;

namespace Auxil.Tests.Common;

/// <summary>Tests for typed ids: validation, equality, ordering, parsing, hashing and JSON.</summary>
public sealed class IdTests
{
	private static readonly JsonSerializerOptions Compact = new();

	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string key) => Id<IdNpc>.Parse(key).Key.ShouldBe(key),
			["maren", "market", "base/maren", "mods/a.b/maren-2_x", "7th"]
		);

		Cases.Each(
			(string key, string message) =>
				Should.Throw<FormatException>(() => Id<IdNpc>.Parse(key)).Message.ShouldBe(message),
			[
				("", "an id cannot be empty"),
				("Maren", "id 'Maren' must be lower case, such as 'maren'"),
				("ma ren", "id 'ma ren' cannot contain white space; use '-' or '_'"),
				(" maren", "id ' maren' cannot contain white space; use '-' or '_'"),
				(
					"-maren",
					"id '-maren' must start each part with a lower-case letter or a digit, but has '-' at position 0"
				),
				("base//maren", "id 'base//maren' has an empty part at position 5"),
				("/maren", "id '/maren' has an empty part at position 0"),
				("maren/", "id 'maren/' cannot end with '/'"),
				(
					"base/.maren",
					"id 'base/.maren' must start each part with a lower-case letter or a digit, but has '.' at position 5"
				),
				(
					"npc:maren",
					"id 'npc:maren' cannot contain ':'; use lower-case letters, digits, '-', '_', '.' and '/'"
				),
				(
					"mär",
					"id 'mär' cannot contain 'ä'; use lower-case letters, digits, '-', '_', '.' and '/'"
				),
			]
		);
	}

	[Fact]
	public void Problem_Null_SaysSo() => Id<IdNpc>.Problem(null).ShouldBe("an id cannot be null");

	[Fact]
	public void TryParse()
	{
		bool parsed = Id<IdNpc>.TryParse("maren", out Id<IdNpc> id);

		parsed.ShouldBeTrue();
		id.Key.ShouldBe("maren");

		Cases.Each(
			(string? key) =>
			{
				bool parsed2 = Id<IdNpc>.TryParse(key, out Id<IdNpc> id2);

				parsed2.ShouldBeFalse();
				id2.IsEmpty.ShouldBeTrue();
			},
			[null, "", "Maren"]
		);
	}

	[Fact]
	public void Equals_Works()
	{
		Id<IdNpc> first = Id<IdNpc>.Parse("maren");
		Id<IdNpc> second = Id<IdNpc>.Parse("maren");

		(first == second).ShouldBeTrue();
		first.Equals((object)second).ShouldBeTrue();
		first.GetHashCode().ShouldBe(second.GetHashCode());
		(first != Id<IdNpc>.Parse("maran")).ShouldBeTrue();

		Id<IdNpc>.Parse("maren").Equals(Id<IdPlace>.Parse("maren")).ShouldBeFalse();
	}

	[Fact]
	public void CompareTo_IsOrdinal_SoUnderscoreSortsBeforeLowerCaseLetters()
	{
		string[] keys = ["b", "a_b", "a-b", "a.b", "a1", "aa", "a"];
		List<Id<IdNpc>> ids = keys.Select(Id<IdNpc>.Parse).Order().ToList();

		ids.Select(id => id.Key).ShouldBe(["a", "a-b", "a.b", "a1", "a_b", "aa", "b"]);
	}

	[Fact]
	public void Operators_CompareByKey()
	{
		Id<IdNpc> a = Id<IdNpc>.Parse("a");
		Id<IdNpc> b = Id<IdNpc>.Parse("b");

		(a < b).ShouldBeTrue();
		(a <= Id<IdNpc>.Parse("a")).ShouldBeTrue();
		(b > a).ShouldBeTrue();
		(b >= Id<IdNpc>.Parse("b")).ShouldBeTrue();
		(b < a).ShouldBeFalse();
	}

	[Fact]
	public void Hash_IsTheStableHashOfTheKey_SoItNeverChanges()
	{
		Id<IdNpc> id = Id<IdNpc>.Parse("maren");

		id.Hash.ShouldBe(StableHash.Of("maren"));
		id.Hash.ShouldBe(Id<IdPlace>.Parse("maren").Hash);
		id.Hash.ShouldNotBe(Id<IdNpc>.Parse("maran").Hash);
	}

	[Fact]
	public void ToString_IsTheKey_AndDisplayStringAddsTheKind()
	{
		Id<IdNpc> npc = Id<IdNpc>.Parse("maren");
		Id<IdPlace> place = Id<IdPlace>.Parse("market");

		npc.ToString().ShouldBe("maren");
		npc.ToDisplayString().ShouldBe("id_npc:maren");
		place.ToDisplayString().ShouldBe("location:market");
		Id<IdPlace>.Kind.ShouldBe("location");
	}

	[Fact]
	public void Default_IsTheEmptyId_ThatEqualsOnlyItselfAndSortsFirst()
	{
		Id<IdNpc> empty = default;

		empty.IsEmpty.ShouldBeTrue();
		empty.Key.ShouldBe(string.Empty);
		empty.ToString().ShouldBe(string.Empty);
		empty.Hash.ShouldBe(StableHash.Of(string.Empty));
		empty.Equals(default).ShouldBeTrue();
		empty.Equals(Id<IdNpc>.Parse("a")).ShouldBeFalse();
		empty.CompareTo(Id<IdNpc>.Parse("a")).ShouldBeLessThan(0);
		empty.GetHashCode().ShouldBe(default(Id<IdNpc>).GetHashCode());
	}

	[Fact]
	public void Json_Works()
	{
		Json.Serialize(Id<IdNpc>.Parse("base/maren"), Compact).ShouldBe("\"base/maren\"");

		IdHolder holder = new(
			Id<IdNpc>.Parse("maren"),
			Id<IdPlace>.Parse("market"),
			[Id<IdPlace>.Parse("inn"), Id<IdPlace>.Parse("base/docks")],
			new Dictionary<Id<IdNpc>, int>
			{
				[Id<IdNpc>.Parse("tomas")] = 3,
				[Id<IdNpc>.Parse("base/ines")] = -1,
			}
		);

		string json = Json.Serialize(holder, Compact);
		IdHolder? back = Json.Deserialize<IdHolder>(json);

		json.ShouldContain("\"Trust\":{\"tomas\":3,\"base/ines\":-1}");
		back.ShouldNotBeNull();
		back.Owner.ShouldBe(holder.Owner);
		back.Home.ShouldBe(holder.Home);
		back.Visited.ShouldBe(holder.Visited);
		back.Trust.ShouldBe(holder.Trust);

		IdHolder? back2 = Json.Deserialize<IdHolder>(
			"{\"Owner\":\"a\",\"Home\":null,\"Visited\":[],\"Trust\":{}}"
		);

		back2.ShouldNotBeNull();
		back2.Home.ShouldBeNull();

		JsonException exception = Should.Throw<JsonException>(() =>
			Json.Deserialize<Id<IdNpc>>("\"Maren\"")
		);

		exception.Message.ShouldContain("must be lower case");

		Should
			.Throw<JsonException>(() =>
				Json.Deserialize<Dictionary<Id<IdNpc>, int>>("{\"bad key\":1}")
			)
			.Message.ShouldContain("white space");
		Should
			.Throw<JsonException>(() => Json.Deserialize<Id<IdNpc>>("12"))
			.Message.ShouldContain("must be text");
		Should
			.Throw<JsonException>(() => Json.Serialize(default(Id<IdNpc>), Compact))
			.Message.ShouldContain("empty id_npc id cannot be written");
		Should
			.Throw<JsonException>(() =>
				Json.Serialize(new Dictionary<Id<IdNpc>, int> { [default] = 1 }, Compact)
			)
			.Message.ShouldContain("cannot be written");
	}
}
