namespace Auxil.Data;

/// <summary>An id inside a definition that points at a definition of another kind, with where it was written.</summary>
/// <param name="Target">The label type of the id, such as the place type for an <c>Id&lt;Place&gt;</c>.</param>
/// <param name="Key">The key that was written.</param>
/// <param name="Location">Where the key is in its file.</param>
[PublicAPI]
public sealed record RegistryReference(Type Target, string Key, RegistryLocation Location);
