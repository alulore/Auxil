namespace Auxil.Collections;

/// <summary>
/// Items with one-way links between them, such as skills that need other skills, recipes made from other recipes, or
/// the lines of a conversation. It answers what comes before or after an item, what can be done next, what cannot be
/// reached, and whether there is a loop.
/// </summary>
/// <remarks>
/// A link goes from what comes first to what comes after it. Loops are allowed: a conversation may come back to an
/// earlier line. Only <see cref="InOrder" /> needs a graph without them. Lists come in the order the items were added
/// unless a method says otherwise, so they are the same on every run. Not thread-safe while it is being changed.
/// </remarks>
/// <example>
/// <code>
/// Graph&lt;string&gt; skills = new();
/// skills.Link("mining", "smithing");       // mining comes before smithing
/// skills.Link("smithing", "armour");
///
/// skills.Ready(done: ["mining"]);          // smithing
/// skills.Before("armour");                 // mining, smithing
/// </code>
/// </example>
/// <typeparam name="T">The item type, such as a name, an id or your own type.</typeparam>
[PublicAPI]
public sealed class Graph<T>
	where T : notnull
{
	private readonly Dictionary<T, Node> _nodes;
	private long _nextSequence;

	/// <summary>Creates an empty graph.</summary>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public Graph(IEqualityComparer<T>? comparer = null)
	{
		_nodes = [with(comparer)];
	}

	/// <summary>How many items there are.</summary>
	public int Count => _nodes.Count;

	/// <summary>Every item, in the order they were added.</summary>
	public IReadOnlyList<T> Items => InAddedOrder(_nodes.Values);

	/// <summary>Restores a graph from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public static Graph<T> FromState(GraphState<T> state, IEqualityComparer<T>? comparer = null)
	{
		ArgumentNullException.ThrowIfNull(state);

		Graph<T> graph = new(comparer);

		foreach (T item in state.Items)
		{
			graph.Add(item);
		}

		foreach (GraphLink<T> link in state.Links)
		{
			graph.Link(link.From, link.To);
		}

		return graph;
	}

	/// <summary>Captures every item and link.</summary>
	public GraphState<T> ToState() =>
		new(
			Items,
			[
				.. _nodes
					.Values.OrderBy(node => node.Sequence)
					.SelectMany(node =>
						node.Next.Select(next => new GraphLink<T>(node.Item, next.Item))
					),
			]
		);

	/// <summary>Whether the item is in the graph.</summary>
	/// <param name="item">The item.</param>
	public bool Contains(T item) => _nodes.ContainsKey(item);

	/// <summary>Adds an item without links. <see cref="Link(T, T)" /> adds missing items by itself.</summary>
	/// <param name="item">The item.</param>
	/// <returns>True if it is new.</returns>
	public bool Add(T item)
	{
		int count = Count;
		FindOrAdd(item);

		return Count > count;
	}

	/// <summary>Links two items, adding the ones that are not there yet.</summary>
	/// <param name="from">What comes first.</param>
	/// <param name="to">What comes after it.</param>
	/// <returns>True if the link is new.</returns>
	public bool Link(T from, T to)
	{
		Node first = FindOrAdd(from);
		Node second = FindOrAdd(to);

		if (first.Next.Contains(second))
		{
			return false;
		}

		first.Next.Add(second);
		second.Previous.Add(first);

		return true;
	}

	/// <summary>Removes the link between two items. The items stay.</summary>
	/// <param name="from">What comes first.</param>
	/// <param name="to">What comes after it.</param>
	/// <returns>True if there was one.</returns>
	public bool Unlink(T from, T to) =>
		_nodes.TryGetValue(from, out Node? first)
		&& _nodes.TryGetValue(to, out Node? second)
		&& first.Next.Remove(second)
		&& second.Previous.Remove(first);

	/// <summary>Removes an item and all its links.</summary>
	/// <param name="item">The item.</param>
	/// <returns>True if it was there.</returns>
	public bool Remove(T item)
	{
		if (!_nodes.Remove(item, out Node? node))
		{
			return false;
		}

		foreach (Node next in node.Next)
		{
			next.Previous.Remove(node);
		}

		foreach (Node previous in node.Previous)
		{
			previous.Next.Remove(node);
		}

		return true;
	}

	/// <summary>The items straight after an item: one link away, in the order they were linked.</summary>
	/// <param name="item">An item in the graph.</param>
	public IReadOnlyList<T> Next(T item) => [.. Find(item).Next.Select(node => node.Item)];

	/// <summary>The items straight before an item: one link away, in the order they were linked.</summary>
	/// <param name="item">An item in the graph.</param>
	public IReadOnlyList<T> Previous(T item) => [.. Find(item).Previous.Select(node => node.Item)];

	/// <summary>Everything that comes after an item, however many links away, such as what a skill leads to. The item itself is not in it.</summary>
	/// <param name="item">An item in the graph.</param>
	public IReadOnlyList<T> After(T item)
	{
		Node start = Find(item);

		return InAddedOrder(Reach(start, node => node.Next).Where(node => node != start));
	}

	/// <summary>Everything that comes before an item, however many links away, such as all that a skill needs. The item itself is not in it.</summary>
	/// <param name="item">An item in the graph.</param>
	public IReadOnlyList<T> Before(T item)
	{
		Node start = Find(item);

		return InAddedOrder(Reach(start, node => node.Previous).Where(node => node != start));
	}

	/// <summary>
	/// The items that no path of links from an item leads to, such as the lines of a conversation nobody can ever get
	/// to.
	/// </summary>
	/// <param name="item">An item in the graph, such as the first line.</param>
	public IReadOnlyList<T> UnreachableFrom(T item) =>
		InAddedOrder(_nodes.Values.Except(Reach(Find(item), node => node.Next)));

	/// <summary>
	/// What can be done next: the items that are not done and have everything straight before them done. Items without
	/// anything before them are always ready.
	/// </summary>
	/// <param name="done">What is done. An item that is not in the graph is ignored, so an old save still works.</param>
	public IReadOnlyList<T> Ready(params IEnumerable<T> done)
	{
		ArgumentNullException.ThrowIfNull(done);

		HashSet<T> finished = [with(_nodes.Comparer), .. done];

		return InAddedOrder(
			_nodes.Values.Where(node =>
				!finished.Contains(node.Item)
				&& node.Previous.TrueForAll(previous => finished.Contains(previous.Item))
			)
		);
	}

	/// <summary>
	/// Every item, each after everything before it. Where several could come next, the one added first does.
	/// </summary>
	/// <exception cref="InvalidOperationException">The graph has a loop. The message names it.</exception>
	public IReadOnlyList<T> InOrder()
	{
		Dictionary<Node, int> waitingFor = _nodes.Values.ToDictionary(
			node => node,
			node => node.Previous.Count
		);
		PriorityQueue<Node, long> ready = new(
			_nodes
				.Values.Where(node => node.Previous.Count == 0)
				.Select(node => (node, node.Sequence))
		);
		List<T> order = [];

		while (ready.TryDequeue(out Node? node, out _))
		{
			order.Add(node.Item);

			foreach (Node next in node.Next.Where(next => --waitingFor[next] == 0))
			{
				ready.Enqueue(next, next.Sequence);
			}
		}

		return order.Count == Count
			? order
			: throw new InvalidOperationException(
				$"The graph has a loop, so it has no order: {string.Join(" -> ", FindLoop() ?? [])}."
			);
	}

	/// <summary>Finds a loop: items that lead back to where they started.</summary>
	/// <returns>The items along it, with the first one again at the end, or null when there is no loop.</returns>
	public IReadOnlyList<T>? FindLoop()
	{
		HashSet<Node> finished = [];

		foreach (Node start in _nodes.Values.OrderBy(node => node.Sequence))
		{
			if (FindLoop(start, finished) is { } loop)
			{
				return loop;
			}
		}

		return null;
	}

	/// <summary>Walks forward from a node, keeping the path it took. Meeting a node of that path again is a loop.</summary>
	private static T[]? FindLoop(Node start, HashSet<Node> finished)
	{
		List<Node> path = [];
		HashSet<Node> started = [];
		Stack<(Node Node, bool IsLeaving)> steps = new([(start, false)]);

		while (steps.TryPop(out (Node Node, bool IsLeaving) step))
		{
			if (step.IsLeaving)
			{
				path.RemoveAt(path.Count - 1);
				finished.Add(step.Node);

				continue;
			}

			if (finished.Contains(step.Node))
			{
				continue;
			}

			if (!started.Add(step.Node))
			{
				return
				[
					.. path.Skip(path.IndexOf(step.Node))
						.Append(step.Node)
						.Select(node => node.Item),
				];
			}

			path.Add(step.Node);
			steps.Push((step.Node, true));

			foreach (Node next in step.Node.Next.AsEnumerable().Reverse())
			{
				steps.Push((next, false));
			}
		}

		return null;
	}

	private static T[] InAddedOrder(IEnumerable<Node> nodes) =>
		[.. nodes.OrderBy(node => node.Sequence).Select(node => node.Item)];

	/// <summary>The start and everything that following the links from it leads to.</summary>
	private static HashSet<Node> Reach(Node start, Func<Node, List<Node>> links)
	{
		HashSet<Node> reached = [start];
		Stack<Node> waiting = new([start]);

		while (waiting.TryPop(out Node? node))
		{
			foreach (Node next in links(node).Where(reached.Add))
			{
				waiting.Push(next);
			}
		}

		return reached;
	}

	private Node Find(T item) =>
		_nodes.TryGetValue(item, out Node? node)
			? node
			: throw new ArgumentException($"{item} is not in the graph.", nameof(item));

	private Node FindOrAdd(T item)
	{
		if (!_nodes.TryGetValue(item, out Node? node))
		{
			node = new Node(item, _nextSequence++);
			_nodes[item] = node;
		}

		return node;
	}

	private sealed class Node(T item, long sequence)
	{
		internal T Item { get; } = item;

		internal long Sequence { get; } = sequence;

		internal List<Node> Next { get; } = [];

		internal List<Node> Previous { get; } = [];
	}
}
