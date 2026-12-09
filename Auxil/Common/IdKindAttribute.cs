namespace Auxil.Common;

/// <summary>
/// Names the kind of thing an <see cref="Id{T}" /> points at, such as <c>place</c>. It shows up in
/// <see cref="Id{T}.ToDisplayString" /> (<c>place:market</c>) and in registry error messages. Without it,
/// the kind is the name of <c>T</c> in snake case, so a type called <c>PlaceType</c> is <c>place_type</c>.
/// </summary>
/// <param name="name">The kind name, for example <c>place</c>.</param>
[PublicAPI]
[AttributeUsage(
	AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface,
	AllowMultiple = false
)]
public sealed class IdKindAttribute(string name) : Attribute
{
	/// <summary>The kind name.</summary>
	public string Name { get; } = name;
}
