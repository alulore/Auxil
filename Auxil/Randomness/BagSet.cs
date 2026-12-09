using System.Globalization;

namespace Auxil.Randomness;

/// <summary>
/// Many <see cref="ShuffleBag{T}" /> looked up by key. Each key's bag rolls its own dice from
/// <c>seed.At(key)</c>, so a key's results never depend on the order keys are used in. The set owns
/// its dice and saves them.
/// </summary>
/// <typeparam name="TKey">The key type.</typeparam>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed class BagSet<TKey, T>
	where TKey : notnull
{
	private readonly Seed _seed;
	private readonly Func<TKey, SeedPart> _keyPart;
	private readonly int? _avoidRecent;
	private readonly IEqualityComparer<T> _comparer;
	private readonly Dictionary<TKey, Entry> _entries = [];

	/// <summary>Creates an empty set.</summary>
	/// <param name="seed">The seed every key's dice is derived from.</param>
	/// <param name="keyPart">Turns a key into a seed part. Null uses the text of the key.</param>
	/// <param name="avoidRecent">How many recent draws a new round avoids. Null picks a default.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public BagSet(
		Seed seed,
		Func<TKey, SeedPart>? keyPart = null,
		int? avoidRecent = null,
		IEqualityComparer<T>? comparer = null
	)
	{
		_seed = seed;
		_keyPart = keyPart ?? DefaultKeyPart;
		_avoidRecent = avoidRecent;
		_comparer = comparer ?? EqualityComparer<T>.Default;
	}

	/// <summary>The number of keys that have a bag.</summary>
	public int Count => _entries.Count;

	/// <summary>Restores a set from a saved state.</summary>
	/// <param name="state">The state from <see cref="Save" />.</param>
	/// <param name="seed">The seed the set was created with.</param>
	/// <param name="keyPart">Turns a key into a seed part. Null uses the text of the key.</param>
	/// <param name="avoidRecent">How many recent draws a new round avoids. Null picks a default.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public static BagSet<TKey, T> Load(
		BagSetState<TKey, T> state,
		Seed seed,
		Func<TKey, SeedPart>? keyPart = null,
		int? avoidRecent = null,
		IEqualityComparer<T>? comparer = null
	)
	{
		ArgumentNullException.ThrowIfNull(state);

		BagSet<TKey, T> set = new(seed, keyPart, avoidRecent, comparer);

		foreach ((TKey key, BagSetEntry<T> entry) in state.Bags)
		{
			Dice dice = Dice.Load(entry.Dice);
			set._entries[key] = new Entry(
				ShuffleBag<T>.Load(entry.Bag, dice, avoidRecent, comparer),
				dice
			);
		}

		return set;
	}

	/// <summary>Captures every bag and its dice.</summary>
	public BagSetState<TKey, T> Save() =>
		new(
			_entries.ToDictionary(
				pair => pair.Key,
				pair => new BagSetEntry<T>(pair.Value.Bag.Save(), pair.Value.Dice.Save())
			)
		);

	/// <summary>Whether the key has a bag.</summary>
	/// <param name="key">The key.</param>
	public bool Contains(TKey key) => _entries.ContainsKey(key);

	/// <summary>Drops the key's bag, so its next draw starts afresh.</summary>
	/// <param name="key">The key.</param>
	public void Forget(TKey key) => _entries.Remove(key);

	/// <summary>
	/// Draws from the key's bag after syncing the bag to the candidates: items that are no longer
	/// candidates are removed and new ones are added.
	/// </summary>
	/// <param name="key">The key.</param>
	/// <param name="candidates">The items that may be drawn now.</param>
	public T Next(TKey key, IReadOnlyList<T> candidates) => BagFor(key, candidates).Next();

	/// <summary>Like <see cref="Next(TKey, IReadOnlyList{T})" />, but only draws allowed items.</summary>
	/// <param name="key">The key.</param>
	/// <param name="candidates">The items that may be drawn now.</param>
	/// <param name="allowed">Says which candidates may be drawn.</param>
	public T Next(TKey key, IReadOnlyList<T> candidates, Func<T, bool> allowed) =>
		BagFor(key, candidates).Next(allowed);

	private static SeedPart DefaultKeyPart(TKey key) =>
		key switch
		{
			string text => text,
			IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
			_ => key.ToString() ?? string.Empty,
		};

	private ShuffleBag<T> BagFor(TKey key, IReadOnlyList<T> candidates)
	{
		if (!_entries.TryGetValue(key, out Entry? entry))
		{
			Dice dice = _seed.At(_keyPart(key)).Dice();
			entry = new Entry(new ShuffleBag<T>(candidates, dice, _avoidRecent, _comparer), dice);
			_entries[key] = entry;

			return entry.Bag;
		}

		foreach (T item in entry.Bag.Items.Where(i => !candidates.Contains(i, _comparer)).ToList())
		{
			entry.Bag.Remove(item);
		}

		foreach (T candidate in candidates.Where(c => !entry.Bag.Items.Contains(c, _comparer)))
		{
			entry.Bag.Add(candidate);
		}

		return entry.Bag;
	}

	private sealed record Entry(ShuffleBag<T> Bag, Dice Dice);
}
