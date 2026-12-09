using System.Diagnostics.CodeAnalysis;

namespace Auxil.Randomness;

/// <summary>
/// Draws every item once per round in shuffled order, so nothing repeats until the round is over.
/// When a new round starts, its first picks avoid the most recently drawn items. The bag does not
/// own the dice and does not save it: save your dice too.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed class ShuffleBag<T>
{
	private const int MAX_DEFAULT_AVOID = 3;

	private readonly Dice _dice;
	private readonly int? _avoidRecent;
	private readonly IEqualityComparer<T> _comparer;
	private readonly List<T> _items = [];
	private readonly List<T> _remaining = [];
	private readonly List<T> _recent = [];

	/// <summary>Creates a bag. The first draw starts the first round.</summary>
	/// <param name="items">The items. Duplicates are not allowed.</param>
	/// <param name="dice">The dice that shuffles the bag. The bag does not own it.</param>
	/// <param name="avoidRecent">How many recent draws a new round avoids at its start. Null picks a default from the item count.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public ShuffleBag(
		IEnumerable<T> items,
		Dice dice,
		int? avoidRecent = null,
		IEqualityComparer<T>? comparer = null
	)
	{
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(dice);

		_dice = dice;
		_avoidRecent = avoidRecent;
		_comparer = comparer ?? EqualityComparer<T>.Default;

		foreach (T item in items)
		{
			AddToItems(item);
		}
	}

	/// <summary>Every item in the bag, in the order they were added.</summary>
	public IReadOnlyList<T> Items => _items;

	/// <summary>The number of items in the bag.</summary>
	public int Count => _items.Count;

	/// <summary>The number of items not yet drawn this round.</summary>
	public int Remaining => _remaining.Count;

	private int AvoidCount =>
		Math.Clamp(_avoidRecent ?? DefaultAvoid(Count), 0, Math.Max(Count - 1, 0));

	/// <summary>Restores a bag from a saved state.</summary>
	/// <param name="state">The state from <see cref="Save" />.</param>
	/// <param name="dice">The dice, restored with <see cref="Dice.Load" />.</param>
	/// <param name="avoidRecent">How many recent draws a new round avoids. Null picks a default.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public static ShuffleBag<T> Load(
		ShuffleBagState<T> state,
		Dice dice,
		int? avoidRecent = null,
		IEqualityComparer<T>? comparer = null
	)
	{
		ArgumentNullException.ThrowIfNull(state);

		ShuffleBag<T> bag = new(state.Items, dice, avoidRecent, comparer);
		bag._remaining.AddRange(state.Remaining);
		bag._recent.AddRange(state.Recent);

		return bag;
	}

	/// <summary>Captures the items and the current round. Save the dice separately.</summary>
	public ShuffleBagState<T> Save() => new([.. _items], [.. _remaining], [.. _recent]);

	/// <summary>Draws the next item, starting a new round when the bag is empty.</summary>
	/// <exception cref="InvalidOperationException">The bag has no items.</exception>
	public T Next() => Next(static _ => true);

	/// <summary>
	/// Draws the first allowed item in bag order and leaves the skipped items in place. If no
	/// remaining item is allowed, a new round starts first.
	/// </summary>
	/// <param name="allowed">Says which items may be drawn.</param>
	/// <exception cref="InvalidOperationException">No item is allowed.</exception>
	public T Next(Func<T, bool> allowed) =>
		TryNext(allowed, out T? item)
			? item
			: throw new InvalidOperationException("No item in the bag can be drawn.");

	/// <summary>Like <see cref="Next(Func{T, bool})" />, but returns false when nothing can be drawn.</summary>
	/// <param name="allowed">Says which items may be drawn.</param>
	/// <param name="item">The drawn item.</param>
	public bool TryNext(Func<T, bool> allowed, [MaybeNullWhen(false)] out T item)
	{
		ArgumentNullException.ThrowIfNull(allowed);

		int index = _remaining.FindIndex(x => allowed(x));

		if (index < 0)
		{
			if (!_items.Exists(x => allowed(x)))
			{
				item = default;
				return false;
			}

			StartRound();
			index = _remaining.FindIndex(x => allowed(x));
		}

		item = _remaining[index];
		_remaining.RemoveAt(index);
		_recent.Add(item);

		if (_recent.Count > Count)
		{
			_recent.RemoveAt(0);
		}

		return true;
	}

	/// <summary>Adds an item and slots it into the rest of this round at a random position.</summary>
	/// <param name="item">The item, which must not already be in the bag.</param>
	public void Add(T item)
	{
		AddToItems(item);
		_remaining.Insert(_dice.Range(0, _remaining.Count + 1), item);
	}

	/// <summary>Removes an item from the bag and from the recent draws.</summary>
	/// <param name="item">The item to remove.</param>
	public bool Remove(T item)
	{
		int index = IndexOf(_items, item);

		if (index < 0)
		{
			return false;
		}

		_items.RemoveAt(index);
		_remaining.RemoveAll(x => _comparer.Equals(x, item));
		_recent.RemoveAll(x => _comparer.Equals(x, item));

		return true;
	}

	private void AddToItems(T item)
	{
		if (IndexOf(_items, item) >= 0)
		{
			throw new ArgumentException("The item is already in the bag.", nameof(item));
		}

		_items.Add(item);
	}

	private static int DefaultAvoid(int count) =>
		count >= 2 ? Math.Max(1, Math.Min(MAX_DEFAULT_AVOID, count / 3)) : 0;

	private int IndexOf(List<T> list, T item) => list.FindIndex(x => _comparer.Equals(x, item));

	private void StartRound()
	{
		_remaining.Clear();
		_remaining.AddRange(_items);
		_dice.Shuffle(_remaining);

		int avoid = AvoidCount;

		if (avoid == 0 || _recent.Count == 0)
		{
			return;
		}

		List<T> lastDrawn = _recent.GetRange(
			Math.Max(0, _recent.Count - avoid),
			Math.Min(avoid, _recent.Count)
		);

		for (int i = 0; i < avoid; i++)
		{
			if (IndexOf(lastDrawn, _remaining[i]) < 0)
			{
				continue;
			}

			for (int j = avoid; j < _remaining.Count; j++)
			{
				if (IndexOf(lastDrawn, _remaining[j]) < 0)
				{
					(_remaining[i], _remaining[j]) = (_remaining[j], _remaining[i]);
					break;
				}
			}
		}
	}
}
