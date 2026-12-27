using System.Text.Json;
using Auxil.Collections;
using Auxil.Randomness;

namespace Auxil.Tests.Collections;

/// <summary>Tests for graphs: what comes before and after, what is ready, order, loops, removing and saving.</summary>
public sealed class GraphTests
{
	private const int RANDOM_ITEMS = 7;

	[Fact]
	public void Questions()
	{
		Graph<string> skills = Skills();

		skills.Items.ShouldBe(["mining", "smithing", "armour", "herbs", "potions"]);
		skills.Next("mining").ShouldBe(["smithing"]);
		skills.Previous("mining").ShouldBeEmpty();
		skills.Before("armour").ShouldBe(["mining", "smithing"]);
		skills.After("mining").ShouldBe(["smithing", "armour"]);
		skills.UnreachableFrom("herbs").ShouldBe(["mining", "smithing", "armour"]);
		skills.Ready().ShouldBe(["mining", "herbs"]);
		skills.Ready("mining", "no such skill").ShouldBe(["smithing", "herbs"]);
		skills.InOrder().ShouldBe(["mining", "smithing", "armour", "herbs", "potions"]);
		skills.FindLoop().ShouldBeNull();
	}

	[Fact]
	public void Order_TakesTheItemAddedFirstAmongThoseThatCouldBeNext()
	{
		Graph<string> graph = new();
		graph.Link("late", "last");
		graph.Link("first", "early");
		graph.Link("early", "last");

		graph.InOrder().ShouldBe(["late", "first", "early", "last"]);

		graph.Link("last", "z");
		graph.Link("last", "y");
		graph.Link("first", "z");

		graph.InOrder().ShouldBe(["late", "first", "early", "last", "z", "y"]);
	}

	[Fact]
	public void Loops()
	{
		Graph<string> skills = Skills();
		skills.Link("armour", "mining");

		skills.FindLoop().ShouldBe(["mining", "smithing", "armour", "mining"]);
		skills.After("mining").ShouldBe(["smithing", "armour"]);
		skills.Before("mining").ShouldBe(["smithing", "armour"]);
		Should
			.Throw<InvalidOperationException>(() => skills.InOrder())
			.Message.ShouldBe(
				"The graph has a loop, so it has no order: mining -> smithing -> armour -> mining."
			);

		Graph<string> alone = new();
		alone.Link("a", "a");

		alone.FindLoop().ShouldBe(["a", "a"]);
		alone.Remove("a").ShouldBeTrue();
		alone.Count.ShouldBe(0);
	}

	[Fact]
	public void Changes()
	{
		Graph<string> skills = new(StringComparer.OrdinalIgnoreCase);

		skills.Add("mining").ShouldBeTrue();
		skills.Add("Mining").ShouldBeFalse();
		skills.Link("MINING", "smithing").ShouldBeTrue();
		skills.Link("mining", "Smithing").ShouldBeFalse();
		skills.Link("smithing", "armour").ShouldBeTrue();
		skills.Ready("MINING").ShouldBe(["smithing"]);
		skills.Unlink("mining", "smithing").ShouldBeTrue();
		skills.Unlink("mining", "smithing").ShouldBeFalse();
		skills.Ready().ShouldBe(["mining", "smithing"]);
		skills.Remove("smithing").ShouldBeTrue();
		skills.Remove("smithing").ShouldBeFalse();
		skills.Contains("smithing").ShouldBeFalse();
		skills.Ready().ShouldBe(["mining", "armour"]);
		Should.Throw<ArgumentException>(() => skills.Before("smithing"));
		skills.Link("mining", "armour").ShouldBeTrue();
		skills.Remove("armour").ShouldBeTrue();
		skills.Next("mining").ShouldBeEmpty();
	}

	[Fact]
	public void LongChain_IsNoProblem()
	{
		Graph<int> chain = Build(Enumerable.Range(0, 5_000).Select(i => (i, i + 1)));

		chain.FindLoop().ShouldBeNull();
		chain.After(0).Count.ShouldBe(5_000);
		chain.InOrder().ShouldBe(Enumerable.Range(0, 5_001));
	}

	[Fact]
	public void RandomGraphs_MatchASlowTableOfWhatLeadsWhere() =>
		Cases.Each(
			(int seed) =>
			{
				Dice dice = Seed.From("graph").At(seed).Dice();
				(int From, int To)[] links =
				[
					.. Enumerable
						.Range(0, seed % 12)
						.Select(_ => (dice.Range(0, RANDOM_ITEMS), dice.Range(0, RANDOM_ITEMS))),
				];
				Graph<int> graph = Build(links);
				bool[,] leads = Table(links);
				bool hasLoop = graph.Items.Any(item => leads[item, item]);

				graph
					.Items.Select(item => string.Join(",", graph.After(item)))
					.ShouldBe(graph.Items.Select(item => Row(graph, item, to => leads[item, to])));
				graph
					.Items.Select(item => string.Join(",", graph.Before(item)))
					.ShouldBe(
						graph.Items.Select(item => Row(graph, item, from => leads[from, item]))
					);
				(graph.FindLoop() is not null).ShouldBe(hasLoop);
				IsRealLoop(graph.FindLoop() ?? [], links).ShouldBeTrue();
				OrderOrNull(graph)
					.ShouldSatisfyAllConditions(order =>
						IsOrdered(order, graph, links, hasLoop).ShouldBeTrue()
					);
			},
			[.. Enumerable.Range(0, 100)]
		);

	[Fact]
	public void State()
	{
		Graph<string> skills = Skills();
		skills.Add("alone");

		string json = JsonSerializer.Serialize(skills.ToState());
		Graph<string> restored = Graph<string>.FromState(
			JsonSerializer.Deserialize<GraphState<string>>(json).ShouldNotBeNull()
		);

		restored.Items.ShouldBe(skills.Items);
		restored.Before("armour").ShouldBe(["mining", "smithing"]);
		JsonSerializer.Serialize(restored.ToState()).ShouldBe(json);
	}

	private static Graph<string> Skills()
	{
		Graph<string> skills = new();
		skills.Link("mining", "smithing");
		skills.Link("smithing", "armour");
		skills.Link("herbs", "potions");

		return skills;
	}

	private static Graph<int> Build(IEnumerable<(int From, int To)> links)
	{
		Graph<int> graph = new();

		foreach ((int from, int to) in links)
		{
			graph.Link(from, to);
		}

		return graph;
	}

	/// <summary>Which item leads to which over one or more links, worked out by trying every item in between.</summary>
	private static bool[,] Table((int From, int To)[] links)
	{
		bool[,] leads = new bool[RANDOM_ITEMS, RANDOM_ITEMS];

		foreach ((int from, int to) in links)
		{
			leads[from, to] = true;
		}

		for (int middle = 0; middle < RANDOM_ITEMS; middle++)
		{
			for (int from = 0; from < RANDOM_ITEMS; from++)
			{
				for (int to = 0; to < RANDOM_ITEMS; to++)
				{
					leads[from, to] |= leads[from, middle] && leads[middle, to];
				}
			}
		}

		return leads;
	}

	private static string Row(Graph<int> graph, int item, Func<int, bool> isReached) =>
		string.Join(",", graph.Items.Where(other => other != item && isReached(other)));

	private static bool IsRealLoop(IReadOnlyList<int> loop, (int From, int To)[] links) =>
		loop.Count == 0
		|| (loop[0] == loop[^1] && loop.Zip(loop.Skip(1)).All(step => links.Contains(step)));

	private static List<int>? OrderOrNull(Graph<int> graph)
	{
		try
		{
			return [.. graph.InOrder()];
		}
		catch (InvalidOperationException)
		{
			return null;
		}
	}

	private static bool IsOrdered(
		List<int>? order,
		Graph<int> graph,
		(int From, int To)[] links,
		bool hasLoop
	) =>
		order is null
			? hasLoop
			: order.Count == graph.Count
				&& Array.TrueForAll(links, link =>
					order.IndexOf(link.From) < order.IndexOf(link.To)
				);
}
