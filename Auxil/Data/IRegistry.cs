namespace Auxil.Data;

/// <summary>What a <see cref="RegistrySet" /> needs to know about a <see cref="Registry{T}" />, whatever its definition type.</summary>
[PublicAPI]
public interface IRegistry
{
	/// <summary>The definition type.</summary>
	Type DefinitionType { get; }

	/// <summary>The kind name used in messages, such as <c>place</c>.</summary>
	string Kind { get; }

	/// <summary>The keys of all definitions, in ordinal order.</summary>
	IReadOnlyList<string> Keys { get; }

	/// <summary>Every id inside the definitions that points at another definition, in file order.</summary>
	IReadOnlyList<RegistryReference> References { get; }

	/// <summary>Whether a definition has this key.</summary>
	/// <param name="key">The key.</param>
	bool ContainsKey(string key);
}
