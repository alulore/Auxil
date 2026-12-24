using System.Text.Json;
using JetBrains.Annotations;
using Json = Auxil.Utilities.Json;

namespace Auxil.Tests.Utilities;

[TestSubject(typeof(Json))]
public sealed class JsonTest
{
	[Fact]
	public void Serialize()
	{
		string json = Json.Serialize(new { Name = "test", Value = 1 });

		json.ShouldContain("\n  \"Name\": \"test\"");
		json.ShouldContain("\n  \"Value\": 1");

		JsonSerializerOptions compact = new() { WriteIndented = false };

		string json2 = Json.Serialize(new { Name = "test" }, compact);

		json2.ShouldBe("{\"Name\":\"test\"}");

		Json.Serialize<object?>(null).ShouldBe("null");
	}

	[Fact]
	public void Deserialize()
	{
		TestPayload payload = new() { Name = "hello", Count = 42 };

		string json = Json.Serialize(payload);

		Json.Deserialize<TestPayload>(json).ShouldBe(payload);

		JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };

		Json.Deserialize<TestPayload>("""{"name":"x","count":3}""", options)
			.ShouldBe(new TestPayload { Name = "x", Count = 3 });
	}

	[Fact]
	public void DeserializeSingleOrList()
	{
		Cases.Each(
			(string json) => Json.DeserializeSingleOrList<int>(json).ShouldBe(new[] { 1, 2, 3 }),
			["[1, 2, 3]", "[1,2,3]"]
		);

		List<TestPayload> result = Json.DeserializeSingleOrList<TestPayload>(
			"""{"Name":"single","Count":1}"""
		);

		result.Count.ShouldBe(1);
		result[0].Name.ShouldBe("single");
		result[0].Count.ShouldBe(1);

		Cases.Each(
			(string json) => Json.DeserializeSingleOrList<int>(json).ShouldBeEmpty(),
			["", "   ", "null"]
		);

		Json.DeserializeSingleOrList<int>("5").ShouldBe([5]);
		Should.Throw<JsonException>(() => Json.DeserializeSingleOrList<int>("\"five\""));
		Json.DeserializeSingleOrList<string>("[\"a\", null, \"b\"]").ShouldBe(["a", "b"]);

		JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };

		List<TestPayload> result2 = Json.DeserializeSingleOrList<TestPayload>(
			"""[{"name":"a","count":1},{"NAME":"b","COUNT":2}]""",
			options
		);

		result2.Select(item => item.Name).ShouldBe(["a", "b"]);
		result2.Select(item => item.Count).ShouldBe([1, 2]);

		Should.Throw<JsonException>(() => Json.DeserializeSingleOrList<int>("not json"));
	}

	private sealed class TestPayload : IEquatable<TestPayload>
	{
		public string Name { get; init; } = string.Empty;
		public int Count { get; init; }

		public bool Equals(TestPayload? other) =>
			other is not null && Name == other.Name && Count == other.Count;

		public override bool Equals(object? obj) => Equals(obj as TestPayload);

		public override int GetHashCode() => HashCode.Combine(Name, Count);
	}
}
