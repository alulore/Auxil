using System.Globalization;
using System.Text;

namespace Auxil.Collections;

/// <summary>
/// A base number with named changes on top that can end by themselves, such as a speed of 10 with boots for +3 and
/// a potion for +50% that wears off, or a price with a discount for a week. It never reads a clock: you keep a
/// <c>currentTime</c> number, count it up yourself and pass it in, in any unit (seconds, turns, days) as long as
/// every call uses the same one.
/// </summary>
/// <remarks>
/// <para>
/// Plain amounts are added to the base first, and then the percentages, which are added together: two layers of
/// +10% make +20%. Together they never take away more than 100%. The order the layers were added in makes no
/// difference to the result.
/// </para>
/// <para>
/// A key has one layer. Adding a key again replaces its layer, so refreshing a blessing does not stack it by
/// accident; use two keys when both should count. The base is never changed by a layer, so when every layer is
/// gone the value is exactly the base again.
/// </para>
/// <para>
/// A layer that has ended stays stored until <see cref="RemoveExpired(double)" /> is called. Not thread-safe.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// double currentTime = 0;
/// LayeredValue&lt;string&gt; speed = new(10);
/// speed.Add("boots", 3);
/// speed.AddPercent("potion", 50, endsAt: currentTime + 8);
///
/// currentTime += delta;                    // every frame, or += 1 every turn
/// double moving = speed.ValueAt(currentTime);
/// </code>
/// </example>
/// <typeparam name="TKey">What a change comes from, such as a name, an id or your own type.</typeparam>
[PublicAPI]
public sealed class LayeredValue<TKey>
	where TKey : notnull
{
	private readonly Dictionary<TKey, Entry> _byKey;

	/// <summary>The layers from the smallest amount to the largest, so that rounding does not depend on the order they were added in.</summary>
	private readonly List<Entry> _byAmount = [];

	private long _nextSequence;

	/// <summary>Creates a value with no layers.</summary>
	/// <param name="baseValue">The number before any layer. Finite.</param>
	/// <param name="comparer">Decides when two keys are the same. Null uses the default comparer.</param>
	public LayeredValue(double baseValue, IEqualityComparer<TKey>? comparer = null)
	{
		Base = baseValue;
		_byKey = [with(comparer)];
	}

	/// <summary>The number before any layer. Finite. Set it when the thing itself changes, such as on a new level.</summary>
	public double Base
	{
		get;
		set
		{
			TimeChecks.RequireFinite(value, nameof(value));
			field = value;
		}
	}

	/// <summary>How many layers are stored, including ones that have ended but are not yet removed.</summary>
	public int Count => _byKey.Count;

	/// <summary>Restores a value from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	/// <param name="comparer">Decides when two keys are the same. Null uses the default comparer.</param>
	public static LayeredValue<TKey> FromState(
		LayeredValueState<TKey> state,
		IEqualityComparer<TKey>? comparer = null
	)
	{
		ArgumentNullException.ThrowIfNull(state);

		LayeredValue<TKey> value = new(state.Base, comparer);

		foreach (ValueLayer<TKey> layer in state.Layers)
		{
			value.Put(layer);
		}

		return value;
	}

	/// <summary>Captures the base and every stored layer. Save your <c>currentTime</c> with it.</summary>
	public LayeredValueState<TKey> ToState() => new(Base, [.. InAddedOrder()]);

	/// <summary>Adds a plain amount, such as +3 from boots. A key that already has a layer gets this one instead.</summary>
	/// <param name="key">What the change comes from.</param>
	/// <param name="amount">How much to add; negative takes away. Finite.</param>
	/// <param name="endsAt">
	/// The moment the layer stops counting, on the same clock as your <c>currentTime</c>: write <c>currentTime + 20</c> for
	/// a layer that lasts 20. Null keeps it until it is removed. Finite.
	/// </param>
	public void Add(TKey key, double amount, double? endsAt = null) =>
		Put(new ValueLayer<TKey>(key, amount, false, endsAt));

	/// <summary>Adds a percentage, such as +50% from a potion. A key that already has a layer gets this one instead.</summary>
	/// <param name="key">What the change comes from.</param>
	/// <param name="percent">How many percent to add: 50 is half as much again, -25 is a quarter less. Finite.</param>
	/// <param name="endsAt">
	/// The moment the layer stops counting, on the same clock as your <c>currentTime</c>: write <c>currentTime + 20</c> for
	/// a layer that lasts 20. Null keeps it until it is removed. Finite.
	/// </param>
	public void AddPercent(TKey key, double percent, double? endsAt = null) =>
		Put(new ValueLayer<TKey>(key, percent, true, endsAt));

	/// <summary>Removes the key's layer.</summary>
	/// <param name="key">The key.</param>
	/// <returns>True if there was one.</returns>
	public bool Remove(TKey key)
	{
		if (!_byKey.Remove(key, out Entry? entry))
		{
			return false;
		}

		_byAmount.Remove(entry);

		return true;
	}

	/// <summary>Removes every layer, which leaves the base.</summary>
	public void Clear()
	{
		_byKey.Clear();
		_byAmount.Clear();
	}

	/// <summary>
	/// The value with every layer that counts at the given time. A layer no longer counts exactly at its end time.
	/// </summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public double ValueAt(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		double amount = 0.0;
		double percent = 0.0;

		foreach (Entry entry in _byAmount)
		{
			if (!entry.CountsAt(currentTime))
			{
				continue;
			}

			if (entry.Layer.IsPercent)
			{
				percent += entry.Layer.Amount;
			}
			else
			{
				amount += entry.Layer.Amount;
			}
		}

		double plain = Base + amount;

		return percent.Equals(0.0) ? plain : plain * Math.Max(0.0, 100.0 + percent) / 100.0;
	}

	/// <summary>
	/// The next moment a layer ends, or null when none will, so a screen can wait for it and need not check every
	/// frame.
	/// </summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	/// <returns>A moment later than <paramref name="currentTime" />, on the same clock.</returns>
	public double? NextChangeAfter(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		return _byAmount
			.Where(entry => entry.CountsAt(currentTime))
			.Min(entry => entry.Layer.EndsAt);
	}

	/// <summary>The layers that count at the given time, in the order they were added.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public IReadOnlyList<ValueLayer<TKey>> LayersAt(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		return [.. InAddedOrder().Where(layer => Counts(layer, currentTime))];
	}

	/// <summary>
	/// Says where the value comes from, such as <c>10, boots +3, potion +50%</c>: the base, then each layer that counts
	/// in the order they were added. For your own wording, use <see cref="LayersAt(double)" />.
	/// </summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public string Explain(double currentTime)
	{
		StringBuilder text = new(Base.ToString(CultureInfo.InvariantCulture));

		foreach (ValueLayer<TKey> layer in LayersAt(currentTime))
		{
			text.Append(
				CultureInfo.InvariantCulture,
				$", {layer.Key} {(layer.Amount < 0.0 ? "" : "+")}{layer.Amount}{(layer.IsPercent ? "%" : "")}"
			);
		}

		return text.ToString();
	}

	/// <summary>Forgets every layer that has ended, so a long game does not keep them forever. The value stays the same.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public void RemoveExpired(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		foreach (Entry entry in _byAmount.Where(entry => !entry.CountsAt(currentTime)).ToList())
		{
			Remove(entry.Layer.Key);
		}
	}

	private static bool Counts(ValueLayer<TKey> layer, double currentTime) =>
		layer.EndsAt is not double endsAt || currentTime < endsAt;

	private IEnumerable<ValueLayer<TKey>> InAddedOrder() =>
		_byAmount.OrderBy(entry => entry.Sequence).Select(entry => entry.Layer);

	private void Put(ValueLayer<TKey> layer)
	{
		TimeChecks.RequireFinite(layer.Amount, nameof(layer.Amount));

		if (layer.EndsAt is double endsAt)
		{
			TimeChecks.RequireFinite(endsAt, nameof(layer.EndsAt));
		}

		Remove(layer.Key);
		Entry entry = new(layer, _nextSequence++);
		_byKey[layer.Key] = entry;
		int index = _byAmount.FindIndex(other => other.Layer.Amount > layer.Amount);
		_byAmount.Insert(index < 0 ? _byAmount.Count : index, entry);
	}

	private sealed record Entry(ValueLayer<TKey> Layer, long Sequence)
	{
		internal bool CountsAt(double currentTime) => Counts(Layer, currentTime);
	}
}
