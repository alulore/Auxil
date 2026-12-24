using System.Text.Json.Nodes;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(JsonExtensions))]
public sealed class JsonExtensionsTest
{
	private static JsonNode? Parse(string json) => JsonNode.Parse(json);

	[Fact]
	public void Get()
	{
		JsonNode? node = Parse("""{"a":{"b":{"c":5}}}""");

		node.Get<int>("a.b.c").ShouldBe(5);

		JsonNode? node2 = Parse("""{"a":{"b":5}}""");

		node2.Get("a.c", 42).ShouldBe(42);

		JsonNode? node3 = Parse("""{"a":5}""");

		node3.Get("x.y.z", 42).ShouldBe(42);

		CultureScope.Run("tr-TR", () =>
		{
			JsonNode? node4 = Parse("""{"d":"1.5","i":"1234","b":"true"}""");

			node4.Get<double>("d").ShouldBe(1.5);
			node4.Get<int>("i").ShouldBe(1234);
			node4.Get<bool>("b").ShouldBeTrue();
		});
	}

	[Fact]
	public void Get_ReturnsDefaultWhenPathCrossesNonObject()
	{
		JsonNode? node = Parse("""{"a":5}""");

		node.Get("a.b", 42).ShouldBe(42);

		JsonNode? node2 = null;

		node2.Get("a", 42).ShouldBe(42);

		JsonNode? node3 = Parse("""{"flag":true}""");

		node3.Get<bool>("flag").ShouldBeTrue();
	}

	[Fact]
	public void Get_ConvertsStringToBool()
	{
		JsonNode? node = Parse("""{"flag":"true","other":"false"}""");

		node.Get<bool>("flag").ShouldBeTrue();
		node.Get<bool>("other").ShouldBeFalse();

		JsonNode? node2 = Parse("""{"count":"5"}""");

		node2.Get<int>("count").ShouldBe(5);

		JsonNode? node3 = Parse("""{"pi":"3.5"}""");

		node3.Get<double>("pi").ShouldBe(3.5);
	}

	[Fact]
	public void Get_ReadsStringFromStringNode()
	{
		JsonNode? node = Parse("""{"name":"hello"}""");

		node.Get<string>("name").ShouldBe("hello");

		JsonNode? node2 = Parse("""{"count":"abc"}""");

		node2.Get("count", 42).ShouldBe(42);

		JsonNode? node3 = Parse("""{"flag":true}""");

		node3.Get<string>("flag", "fallback").ShouldBe("fallback");
	}

	[Fact]
	public void Get_EmptyPathReadsRootValue()
	{
		JsonNode node = JsonValue.Create(7);

		node.Get<int>("").ShouldBe(7);

		JsonNode? node2 = Parse("""{"a":1}""");

		node2.Get<int>("").ShouldBe(0);

		JsonNode? node3 = JsonValue.Create<string?>(null);

		node3.Get("", 42).ShouldBe(42);
	}

	[Fact]
	public void Get_NodeBuiltInCode_ReadsAsAnyNumberTypeThatHoldsTheValue()
	{
		JsonObject node = new()
		{
			["count"] = 5,
			["big"] = 3_000_000_000L,
			["half"] = 2.5,
		};

		node.Get<double>("count").ShouldBe(5.0);
		node.Get<long>("count").ShouldBe(5L);
		node.Get<long>("big").ShouldBe(3_000_000_000L);
		node.Get<int>("big", -1).ShouldBe(-1);
		node.Get<int>("half", -1).ShouldBe(-1);
		node.Get<double>("half").ShouldBe(2.5);

		JsonObject node2 = new() { ["count"] = 5 };

		node2.Get<string>("count", "none").ShouldBe("none");
	}
}
