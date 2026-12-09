using System.Text.Json;
using Auxil.Common;
using Auxil.Randomness;
using Auxil.Utilities;

namespace Auxil.Tests.Common;

/// <summary>Tests for typed ids: validation, equality, ordering, parsing, hashing and JSON.</summary>
public sealed class IdTests
{
	private static readonly JsonSerializerOptions Compact = new();

	[Theory]
	[InlineData("maren")]
	[InlineData("market")]
	[InlineData("base/maren")]
	[InlineData("mods/a.b/maren-2_x")]
	[InlineData("7th")]
	public void Parse_ValidKey_KeepsTheKey(string key) => Id<IdNpc>.Parse(key).Key.ShouldBe(key);

	[Theory]
	[InlineData("", "An id cannot be empty.")]
	[InlineData(
		"Maren",
		"The id 'Maren' has the upper-case letter 'M' at position 0; ids are lower case, such as 'maren'."
	)]
	[InlineData("ma ren", "The id 'ma ren' has white space at position 2; use '-' or '_' instead.")]
	[InlineData(" maren", "The id ' maren' has white space at position 0; use '-' or '_' instead.")]
	[InlineData(
		"-maren",
		"The id '-maren' has '-' at position 0, but each part must start with a lower-case letter or a digit."
	)]
	[InlineData(
		"base//maren",
		"The id 'base//maren' has an empty part before the '/' at position 5."
	)]
	[InlineData("/maren", "The id '/maren' has an empty part before the '/' at position 0.")]
	[InlineData("maren/", "The id 'maren/' cannot end with '/'.")]
	[InlineData(
		"base/.maren",
		"The id 'base/.maren' has '.' at position 5, but each part must start with a lower-case letter or a digit."
	)]
	[InlineData(
		"npc:maren",
		"The id 'npc:maren' has the character ':' at position 3; ids use lower-case letters, digits, '-', '_', '.' and '/'."
	)]
	[InlineData(
		"mär",
		"The id 'mär' has the character 'ä' at position 1; ids use lower-case letters, digits, '-', '_', '.' and '/'."
	)]
	public void Parse_InvalidKey_SaysWhatIsWrong(string key, string message) =>
		Should.Throw<FormatException>(() => Id<IdNpc>.Parse(key)).Message.ShouldBe(message);

	[Fact]
	public void Problem_Null_SaysSo() => Id<IdNpc>.Problem(null).ShouldBe("An id cannot be null.");

	[Fact]
	public void TryParse_ValidKey_ReturnsTheId()
	{
		bool parsed = Id<IdNpc>.TryParse("maren", out Id<IdNpc> id);

		parsed.ShouldBeTrue();
		id.Key.ShouldBe("maren");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("Maren")]
	public void TryParse_InvalidKey_ReturnsFalseAndTheEmptyId(string? key)
	{
		bool parsed = Id<IdNpc>.TryParse(key, out Id<IdNpc> id);

		parsed.ShouldBeFalse();
		id.IsEmpty.ShouldBeTrue();
	}

	[Fact]
	public void Equals_SameKey_IsEqualWithTheSameHashCode()
	{
		Id<IdNpc> first = Id<IdNpc>.Parse("maren");
		Id<IdNpc> second = Id<IdNpc>.Parse("maren");

		(first == second).ShouldBeTrue();
		first.Equals((object)second).ShouldBeTrue();
		first.GetHashCode().ShouldBe(second.GetHashCode());
		(first != Id<IdNpc>.Parse("maran")).ShouldBeTrue();
	}

	[Fact]
	public void Equals_DifferentIdTypes_AreNeverEqualAsObjects() =>
		Id<IdNpc>.Parse("maren").Equals(Id<IdPlace>.Parse("maren")).ShouldBeFalse();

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
	public void Json_WritesAPlainString() =>
		Json.Serialize(Id<IdNpc>.Parse("base/maren"), Compact).ShouldBe("\"base/maren\"");

	[Fact]
	public void Json_RoundTripsInsideARecord_IncludingListsAndDictionaryKeys()
	{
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
	}

	[Fact]
	public void Json_NullableIdWithNull_StaysNull()
	{
		IdHolder? back = Json.Deserialize<IdHolder>(
			"{\"Owner\":\"a\",\"Home\":null,\"Visited\":[],\"Trust\":{}}"
		);

		back.ShouldNotBeNull();
		back.Home.ShouldBeNull();
	}

	[Fact]
	public void Json_InvalidKey_ThrowsWithTheReasonAndThePath()
	{
		JsonException exception = Should.Throw<JsonException>(() =>
			Json.Deserialize<Id<IdNpc>>("\"Maren\"")
		);

		exception.Message.ShouldContain("upper-case letter 'M'");
	}

	[Fact]
	public void Json_InvalidDictionaryKey_Throws() =>
		Should
			.Throw<JsonException>(() =>
				Json.Deserialize<Dictionary<Id<IdNpc>, int>>("{\"bad key\":1}")
			)
			.Message.ShouldContain("white space");

	[Fact]
	public void Json_NumberInsteadOfString_Throws() =>
		Should
			.Throw<JsonException>(() => Json.Deserialize<Id<IdNpc>>("12"))
			.Message.ShouldContain("must be a string");

	[Fact]
	public void Json_WritingTheEmptyId_Throws() =>
		Should
			.Throw<JsonException>(() => Json.Serialize(default(Id<IdNpc>), Compact))
			.Message.ShouldContain("empty id_npc id cannot be written");

	[Fact]
	public void Json_WritingTheEmptyIdAsKey_Throws() =>
		Should
			.Throw<JsonException>(() =>
				Json.Serialize(new Dictionary<Id<IdNpc>, int> { [default] = 1 }, Compact)
			)
			.Message.ShouldContain("cannot be written");
}
