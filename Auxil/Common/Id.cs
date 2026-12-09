using System.Text.Json.Serialization;
using Auxil.Randomness;

namespace Auxil.Common;

/// <summary>
/// A readable key that names one thing of type <typeparamref name="T" />, such as <c>maren</c> for an NPC
/// or <c>market</c> for a place. <c>Id&lt;Npc&gt;</c> and <c>Id&lt;Place&gt;</c> are different types, so the
/// compiler stops you from passing one where the other is expected. <typeparamref name="T" /> is only a
/// label and is never created.
/// </summary>
/// <remarks>
/// <para>
/// A key is one or more parts joined by <c>/</c>, such as <c>base/maren</c>, where mods can use the part
/// before the slash as their namespace. Each part starts with a lower-case letter or a digit and goes on
/// with lower-case letters, digits, <c>-</c>, <c>_</c> and <c>.</c>. Upper case, spaces, empty parts and
/// every other character are rejected with a message that names the first problem. The colon is kept
/// free for <see cref="ToDisplayString" />, which writes <c>npc:maren</c>.
/// </para>
/// <para>
/// Equality, hashing and ordering are ordinal, so sorting ids gives the same order on every machine.
/// <c>default(Id&lt;T&gt;)</c> is the empty id: it has the key <c>""</c>, <see cref="IsEmpty" /> is true, it
/// equals only itself, sorts first, and cannot be written to JSON. In JSON an id is a plain string, also
/// when used as a dictionary key.
/// </para>
/// </remarks>
/// <typeparam name="T">The kind of thing the id names.</typeparam>
[PublicAPI]
[JsonConverter(typeof(IdJsonConverter<>))]
public readonly struct Id<T> : IEquatable<Id<T>>, IComparable<Id<T>>
{
	private Id(string key)
	{
		RawKey = key;
	}

	private string? RawKey { get; }

	/// <summary>The kind name used by <see cref="ToDisplayString" />: the <see cref="IdKindAttribute" /> name or the type name in snake case.</summary>
	public static string Kind { get; } = IdKinds.NameOf(typeof(T));

	/// <summary>The key, or <c>""</c> for the empty id.</summary>
	public string Key => RawKey ?? string.Empty;

	/// <summary>Whether this is the empty id, which is what <c>default</c> gives.</summary>
	public bool IsEmpty => string.IsNullOrEmpty(RawKey);

	/// <summary>
	/// A number for seeding that is the same on every run and machine: <c>StableHash.Of(Key)</c>. The
	/// kind is not part of it, so ids of different kinds with the same key share a hash.
	/// </summary>
	public ulong Hash => StableHash.Of(Key);

	/// <summary>Makes an id from a key, throwing <see cref="FormatException" /> with the reason when the key is not valid.</summary>
	/// <param name="key">The key, such as <c>maren</c> or <c>base/maren</c>.</param>
	public static Id<T> Parse(string key)
	{
		string? problem = IdKeys.Problem(key);

		return problem is null ? new Id<T>(key) : throw new FormatException(problem);
	}

	/// <summary>Makes an id from a key, returning false when the key is not valid.</summary>
	/// <param name="key">The key, which may be null.</param>
	/// <param name="id">The id when this returns true; otherwise the empty id.</param>
	public static bool TryParse(string? key, out Id<T> id)
	{
		bool isValid = IdKeys.Problem(key) is null;
		id = isValid && key is not null ? new Id<T>(key) : default;

		return isValid;
	}

	/// <summary>Says why a key is not valid, or returns null when it is.</summary>
	/// <param name="key">The key, which may be null.</param>
	public static string? Problem(string? key) => IdKeys.Problem(key);

	/// <summary>Compares two ids by their keys, ordinally.</summary>
	/// <param name="other">The other id.</param>
	public int CompareTo(Id<T> other) => string.CompareOrdinal(Key, other.Key);

	/// <summary>Whether both ids have the same key.</summary>
	/// <param name="other">The other id.</param>
	public bool Equals(Id<T> other) => string.Equals(Key, other.Key, StringComparison.Ordinal);

	/// <inheritdoc />
	public override bool Equals(object? obj) => obj is Id<T> other && Equals(other);

	/// <inheritdoc />
	public override int GetHashCode() => Key.GetHashCode(StringComparison.Ordinal);

	/// <summary>The key.</summary>
	public override string ToString() => Key;

	/// <summary>The kind and the key, such as <c>npc:maren</c>.</summary>
	public string ToDisplayString() => $"{Kind}:{Key}";

	/// <summary>Whether both ids have the same key.</summary>
	/// <param name="left">The first id.</param>
	/// <param name="right">The second id.</param>
	public static bool operator ==(Id<T> left, Id<T> right) => left.Equals(right);

	/// <summary>Whether the ids have different keys.</summary>
	/// <param name="left">The first id.</param>
	/// <param name="right">The second id.</param>
	public static bool operator !=(Id<T> left, Id<T> right) => !left.Equals(right);

	/// <summary>Whether the first key sorts before the second.</summary>
	/// <param name="left">The first id.</param>
	/// <param name="right">The second id.</param>
	public static bool operator <(Id<T> left, Id<T> right) => left.CompareTo(right) < 0;

	/// <summary>Whether the first key sorts after the second.</summary>
	/// <param name="left">The first id.</param>
	/// <param name="right">The second id.</param>
	public static bool operator >(Id<T> left, Id<T> right) => left.CompareTo(right) > 0;

	/// <summary>Whether the first key sorts before the second or is the same.</summary>
	/// <param name="left">The first id.</param>
	/// <param name="right">The second id.</param>
	public static bool operator <=(Id<T> left, Id<T> right) => left.CompareTo(right) <= 0;

	/// <summary>Whether the first key sorts after the second or is the same.</summary>
	/// <param name="left">The first id.</param>
	/// <param name="right">The second id.</param>
	public static bool operator >=(Id<T> left, Id<T> right) => left.CompareTo(right) >= 0;
}
