namespace Auxil.Data;

/// <summary>A problem found while loading or checking data files, with where it is.</summary>
/// <param name="Location">Where the problem is.</param>
/// <param name="Message">What is wrong, such as <c>unknown place 'markt'</c>. It does not say where.</param>
/// <param name="Hint">Extra help such as <c>Did you mean 'market'?</c>, or null.</param>
[PublicAPI]
public sealed record RegistryError(RegistryLocation Location, string Message, string? Hint = null)
{
	/// <summary>Writes the message, then where it is, then the hint: <c>unknown place 'markt' in npcs/maren.json:12:15. Did you mean 'market'?</c></summary>
	public override string ToString() =>
		Hint is null ? $"{Message} in {Location}" : $"{Message} in {Location}. {Hint}";
}
