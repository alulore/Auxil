using System.Diagnostics.CodeAnalysis;
using Auxil.Common;
using Auxil.Common.Text;

namespace Auxil.Data;

/// <summary>
/// A read-only set of definitions of one kind, such as every NPC, loaded from JSON files in a folder. It
/// never changes after it is loaded, so it can be shared between threads; to pick up edited files, load
/// again or use <see cref="Watch" />, which swaps in a new registry each time.
/// </summary>
/// <remarks>
/// <para>
/// Every <c>.json</c> file in the folder and its subfolders is read, in the order of their paths. A file
/// holds one definition object, or an array of definition objects. Each definition is read into
/// <typeparamref name="T" /> with System.Text.Json using camel-case names, case-insensitive matching,
/// enum names as text, and comments and trailing commas allowed. It must have a property named
/// <c>id</c> of type <see cref="Id{T}" /> with <typeparamref name="T" /> as its own type, such as
/// <c>public Id&lt;Npc&gt; Id { get; init; }</c>; do not mark it <c>required</c>, so that a missing id is reported
/// with its position like any other error. A property named <c>id</c> is the only way an id is given.
/// </para>
/// <para>
/// Loading never stops at the first problem: invalid JSON, a definition that is not an object, a missing
/// or invalid or duplicate id, an unknown property and a value of the wrong type are all collected with
/// file, line and column. If there is any error there is no registry. Ids of other kinds inside the
/// definitions are remembered with their positions, so that <see cref="RegistrySet.Validate" /> can check
/// that each of them exists.
/// </para>
/// </remarks>
/// <typeparam name="T">The definition type.</typeparam>
[PublicAPI]
public sealed class Registry<T> : IRegistry
	where T : notnull
{
	private readonly Dictionary<Id<T>, T> _byId;
	private readonly T[] _ordered;
	private readonly Id<T>[] _ids;
	private readonly string[] _keys;

	internal Registry(
		IReadOnlyDictionary<Id<T>, T> definitions,
		IReadOnlyList<RegistryReference> references
	)
	{
		_ids = [.. definitions.Keys.Order()];
		_byId = [with(definitions)];
		_ordered = [.. _ids.Select(id => _byId[id])];
		_keys = [.. _ids.Select(id => id.Key)];
		References = references;
	}

	/// <summary>How many definitions there are.</summary>
	public int Count => _ordered.Length;

	/// <summary>Every definition, ordered by id.</summary>
	public IReadOnlyList<T> All => _ordered;

	/// <summary>Every id, in order.</summary>
	public IReadOnlyList<Id<T>> Ids => _ids;

	/// <inheritdoc />
	public Type DefinitionType => typeof(T);

	/// <inheritdoc />
	public string Kind => Id<T>.Kind;

	/// <inheritdoc />
	public IReadOnlyList<string> Keys => _keys;

	/// <inheritdoc />
	public IReadOnlyList<RegistryReference> References { get; }

	/// <summary>Reads every <c>.json</c> file in the folder and its subfolders. See the class remarks for the file format.</summary>
	/// <param name="folder">The folder. A folder that does not exist is reported as an error.</param>
	/// <param name="options">How to read the files; null uses the defaults.</param>
	public static RegistryLoadResult<T> Load(string folder, RegistryOptions? options = null)
	{
		ArgumentNullException.ThrowIfNull(folder);

		return new RegistryLoader<T>(folder, options ?? new RegistryOptions()).Run();
	}

	/// <summary>
	/// Loads the folder and then keeps it up to date: whenever files in it change, it is read again, and
	/// the new registry replaces the old one only if the new load had no errors. Otherwise the old registry
	/// stays and the errors are reported to <paramref name="onReloaded" />.
	/// </summary>
	/// <param name="folder">The folder. It must exist.</param>
	/// <param name="onReloaded">Called with the result of every reload after the first load, on a background thread. Keep it fast.</param>
	/// <param name="options">How to read the files; null uses the defaults.</param>
	public static RegistryWatcher<T> Watch(
		string folder,
		Action<RegistryLoadResult<T>>? onReloaded = null,
		RegistryOptions? options = null
	)
	{
		ArgumentNullException.ThrowIfNull(folder);

		return new RegistryWatcher<T>(folder, onReloaded, options ?? new RegistryOptions());
	}

	/// <summary>Gets a definition, or throws <see cref="KeyNotFoundException" /> that suggests a similar id.</summary>
	/// <param name="id">The id.</param>
	public T Get(Id<T> id) =>
		_byId.TryGetValue(id, out T? definition)
			? definition
			: throw new KeyNotFoundException(
				$"There is no {Kind} '{id.Key}'."
					+ (Suggest.Hint(id.Key, _keys) is { } hint ? $" {hint}" : string.Empty)
			);

	/// <summary>Gets a definition if there is one.</summary>
	/// <param name="id">The id.</param>
	/// <param name="definition">The definition when this returns true.</param>
	public bool TryGet(Id<T> id, [MaybeNullWhen(false)] out T definition) =>
		_byId.TryGetValue(id, out definition);

	/// <summary>Whether there is a definition with this id.</summary>
	/// <param name="id">The id.</param>
	public bool Contains(Id<T> id) => _byId.ContainsKey(id);

	/// <inheritdoc />
	public bool ContainsKey(string key) => Id<T>.TryParse(key, out Id<T> id) && Contains(id);
}
