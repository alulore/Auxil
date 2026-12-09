using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Auxil.Randomness;

/// <summary>
/// A pile of items with counts and card-style moves: draw, discard, put on top or bottom, shuffle
/// in. Items can repeat. The pile does not own the dice and does not save it: save your dice too.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed class DrawPile<T> : IEnumerable<T>
{
	private readonly Dice _dice;
	private readonly bool _autoReshuffle;
	private readonly List<T> _draw = [];
	private readonly List<T> _discards = [];

	/// <summary>Creates an empty pile.</summary>
	/// <param name="dice">The dice that shuffles the pile. The pile does not own it.</param>
	/// <param name="autoReshuffle">Whether an empty draw pile takes in the shuffled discards when drawing.</param>
	public DrawPile(Dice dice, bool autoReshuffle = true)
	{
		ArgumentNullException.ThrowIfNull(dice);

		_dice = dice;
		_autoReshuffle = autoReshuffle;
	}

	/// <summary>The number of cards in the draw pile.</summary>
	public int DrawCount => _draw.Count;

	/// <summary>The number of cards in the discard pile.</summary>
	public int DiscardCount => _discards.Count;

	/// <summary>The discard pile, with the most recent discard last.</summary>
	public IReadOnlyList<T> Discards => _discards;

	/// <summary>Restores a pile from a saved state.</summary>
	/// <param name="state">The state from <see cref="Save" />.</param>
	/// <param name="dice">The dice, restored with <see cref="Dice.Load" />.</param>
	/// <param name="autoReshuffle">Whether an empty draw pile takes in the shuffled discards when drawing.</param>
	public static DrawPile<T> Load(DrawPileState<T> state, Dice dice, bool autoReshuffle = true)
	{
		ArgumentNullException.ThrowIfNull(state);

		DrawPile<T> pile = new(dice, autoReshuffle);
		pile._draw.AddRange(state.DrawPile);
		pile._discards.AddRange(state.Discards);

		return pile;
	}

	/// <summary>Captures both piles. Save the dice separately.</summary>
	public DrawPileState<T> Save() => new([.. _draw], [.. _discards]);

	/// <summary>Adds copies of an item, each at a uniformly random position in the draw pile.</summary>
	/// <param name="item">The item.</param>
	/// <param name="count">How many copies to add.</param>
	public void Add(T item, int count = 1)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(count);

		for (int i = 0; i < count; i++)
		{
			_draw.Insert(_dice.Range(0, _draw.Count + 1), item);
		}
	}

	/// <summary>Draws the top card, reshuffling the discards first if the draw pile is empty and reshuffling is on.</summary>
	/// <exception cref="InvalidOperationException">Both piles are empty, or the draw pile is empty and reshuffling is off.</exception>
	public T Draw() =>
		TryDraw(out T? item) ? item : throw new InvalidOperationException("The pile is empty.");

	/// <summary>Draws the top card, or returns false when nothing can be drawn.</summary>
	/// <param name="item">The drawn card.</param>
	public bool TryDraw([MaybeNullWhen(false)] out T item)
	{
		PrepareDraw();

		if (_draw.Count == 0)
		{
			item = default;
			return false;
		}

		item = _draw[0];
		_draw.RemoveAt(0);

		return true;
	}

	/// <summary>Draws up to the given number of cards. Returns fewer if the piles run out.</summary>
	/// <param name="count">How many cards to draw.</param>
	public IReadOnlyList<T> Draw(int count)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(count);

		List<T> drawn = [];

		while (drawn.Count < count && TryDraw(out T? item))
		{
			drawn.Add(item);
		}

		return drawn;
	}

	/// <summary>Puts a card on the discard pile.</summary>
	/// <param name="item">The card.</param>
	public void Discard(T item) => _discards.Add(item);

	/// <summary>Puts a card on top of the draw pile.</summary>
	/// <param name="item">The card.</param>
	public void PutOnTop(T item) => _draw.Insert(0, item);

	/// <summary>Puts a card at the bottom of the draw pile.</summary>
	/// <param name="item">The card.</param>
	public void PutOnBottom(T item) => _draw.Add(item);

	/// <summary>Puts a card at a random position in the draw pile.</summary>
	/// <param name="item">The card.</param>
	public void ShuffleIn(T item) => _draw.Insert(_dice.Range(0, _draw.Count + 1), item);

	/// <summary>Reshuffles the draw pile.</summary>
	public void Shuffle() => _dice.Shuffle(_draw);

	/// <summary>Moves the discards into the draw pile, then reshuffles the draw pile.</summary>
	public void ReshuffleDiscards()
	{
		_draw.AddRange(_discards);
		_discards.Clear();
		Shuffle();
	}

	/// <summary>Returns the top card without drawing it. Reshuffles the discards first when the draw pile is empty and reshuffling is on.</summary>
	/// <exception cref="InvalidOperationException">Nothing can be drawn.</exception>
	public T Peek()
	{
		PrepareDraw();

		return _draw.Count > 0
			? _draw[0]
			: throw new InvalidOperationException("The pile is empty.");
	}

	/// <summary>Returns up to the given number of cards from the top of the draw pile without drawing them.</summary>
	/// <param name="count">How many cards to look at.</param>
	public IReadOnlyList<T> Peek(int count)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(count);

		PrepareDraw();

		return _draw.GetRange(0, Math.Min(count, _draw.Count));
	}

	/// <summary>Enumerates the draw pile, top first.</summary>
	public IEnumerator<T> GetEnumerator() => _draw.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	private void PrepareDraw()
	{
		if (_draw.Count == 0 && _autoReshuffle && _discards.Count > 0)
		{
			ReshuffleDiscards();
		}
	}
}
