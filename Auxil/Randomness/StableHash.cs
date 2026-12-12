namespace Auxil.Randomness;

/// <summary>
/// Hashes text and numbers to a 64-bit value that is the same on every run, machine and .NET version,
/// unlike <see cref="string.GetHashCode()" />. Use it to key a roll to a thing, such as which variant
/// a user sees on a given day: <c>StableHash.Of(seed, "user-42", "variant", day)</c>. It is well mixed but not
/// cryptographic: never use it for secrets or passwords.
/// </summary>
/// <remarks>
/// <para>
/// Order matters: <c>Of("a", "b")</c> and <c>Of("b", "a")</c> differ, and text is hashed whole, so
/// <c>Of("ab", "c")</c> differs from <c>Of("a", "bc")</c>. The text <c>"12"</c> and the number 12 differ too.
/// A <c>ulong</c> first argument is a seed that the rest are combined into, so
/// <c>Of(Seed.From("w").Value, "a")</c> equals <c>Seed.From("w").At("a").Value</c>, and
/// <c>Of("a", "b")</c> equals <c>Combine(Of("a"), Of("b"))</c>.
/// </para>
/// <para>
/// The hash is also the common shape for <see cref="ToUnit(ulong)" />, <see cref="Pick{T}(IReadOnlyList{T}, ulong)" />
/// and <see cref="ToShortId(ulong, int)" />. These values are pinned by tests and by the TypeScript reference
/// in tools/randomness, so they never change.
/// </para>
/// </remarks>
[PublicAPI]
public static class StableHash
{
	private const string ALPHABET = "0123456789abcdefghjkmnpqrstvwxyz";
	private const int HASH_BITS = 64;
	private const int BITS_PER_CHAR = 5;
	private const int MAX_SHORT_ID_LENGTH = 13;

	/// <summary>Hashes text. The same text always gives the same hash.</summary>
	/// <param name="text">The text, which must not be null.</param>
	public static ulong Of(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		return Mix.HashText(text);
	}

	/// <summary>Hashes a number. The number 12 and the text <c>"12"</c> give different hashes.</summary>
	/// <param name="value">The number.</param>
	public static ulong Of(long value) => Mix.PartOfNumber(value);

	/// <summary>Hashes two texts in order, the same as <c>Combine(Of(a), Of(b))</c>.</summary>
	/// <param name="a">The first text.</param>
	/// <param name="b">The second text.</param>
	public static ulong Of(string a, string b) => Combine(Of(a), Of(b));

	/// <summary>Hashes three texts in order.</summary>
	/// <param name="a">The first text.</param>
	/// <param name="b">The second text.</param>
	/// <param name="c">The third text.</param>
	public static ulong Of(string a, string b, string c) => Combine(Of(a, b), Of(c));

	/// <summary>Combines a seed or earlier hash with text.</summary>
	/// <param name="seed">The seed or earlier hash.</param>
	/// <param name="text">The text.</param>
	public static ulong Of(ulong seed, string text) => Combine(seed, Of(text));

	/// <summary>Combines a seed or earlier hash with two texts in order.</summary>
	/// <param name="seed">The seed or earlier hash.</param>
	/// <param name="a">The first text.</param>
	/// <param name="b">The second text.</param>
	public static ulong Of(ulong seed, string a, string b) => Combine(Of(seed, a), Of(b));

	/// <summary>Combines a seed or earlier hash with text and then a number, such as a day.</summary>
	/// <param name="seed">The seed or earlier hash.</param>
	/// <param name="text">The text.</param>
	/// <param name="number">The number.</param>
	public static ulong Of(ulong seed, string text, long number) =>
		Combine(Of(seed, text), Of(number));

	/// <summary>Combines a seed or earlier hash with two texts and then a number.</summary>
	/// <param name="seed">The seed or earlier hash.</param>
	/// <param name="a">The first text.</param>
	/// <param name="b">The second text.</param>
	/// <param name="number">The number, such as a day.</param>
	public static ulong Of(ulong seed, string a, string b, long number) =>
		Combine(Of(seed, a, b), Of(number));

	/// <summary>Combines two hashes into one. Order matters: <c>Combine(a, b)</c> differs from <c>Combine(b, a)</c>.</summary>
	/// <param name="first">The first hash or seed.</param>
	/// <param name="second">The hash to fold in.</param>
	public static ulong Combine(ulong first, ulong second) => Mix.Combine(first, second);

	/// <summary>
	/// Turns a hash into a number from 0 up to but not including 1, by its top 53 bits (the same way
	/// <see cref="Dice.Double" /> turns bits into a double).
	/// </summary>
	/// <param name="hash">The hash.</param>
	public static double ToUnit(ulong hash) => DiceCore.ToUnit(hash);

	/// <summary>Picks an item by hash, without bias. The same hash always picks the same item.</summary>
	/// <typeparam name="T">The item type.</typeparam>
	/// <param name="items">The items, which must not be empty.</param>
	/// <param name="hash">The hash.</param>
	public static T Pick<T>(IReadOnlyList<T> items, ulong hash)
	{
		ArgumentNullException.ThrowIfNull(items);

		if (items.Count == 0)
		{
			throw new ArgumentException("There is nothing to pick from.", nameof(items));
		}

		return items[new DiceCore(hash).RangeInt(0, items.Count)];
	}

	/// <summary>Picks an item by the hash of a key, such as a user name.</summary>
	/// <typeparam name="T">The item type.</typeparam>
	/// <param name="items">The items, which must not be empty.</param>
	/// <param name="key">The text to hash.</param>
	public static T Pick<T>(IReadOnlyList<T> items, string key) => Pick(items, Of(key));

	/// <summary>
	/// Turns a hash into a short lower-case id from the top bits, with 5 bits per character. The alphabet
	/// is <c>0-9</c> and <c>a-z</c> without <c>i</c>, <c>l</c>, <c>o</c> and <c>u</c>, so ids are easy to
	/// read aloud and type. Two different things share a 6-character id with odds of 1 in about
	/// 1.07 billion; with 40,000 ids, a clash somewhere is about as likely as not.
	/// </summary>
	/// <param name="hash">The hash.</param>
	/// <param name="length">The number of characters, from 1 to 13. 13 uses all 64 bits.</param>
	public static string ToShortId(ulong hash, int length = 6)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(length, MAX_SHORT_ID_LENGTH);

		return string.Create(length, hash, static (chars, bits) =>
		{
			for (int i = 0; i < chars.Length; i++)
			{
				int shift = HASH_BITS - BITS_PER_CHAR - (i * BITS_PER_CHAR);
				ulong index = (shift >= 0 ? bits >> shift : bits << -shift) & 31;
				chars[i] = ALPHABET[(int)index];
			}
		});
	}
}
