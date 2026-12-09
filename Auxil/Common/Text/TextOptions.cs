namespace Auxil.Common.Text;

/// <summary>Options controlling character counting.</summary>
[PublicAPI]
public sealed record TextOptions
{
	/// <summary>Excludes end-of-line characters from character counts.</summary>
	public bool ExcludeEndLineCharacters { get; init; } = true;

	/// <summary>Additional characters to exclude from character counts.</summary>
	public IReadOnlyList<char> CharactersToExclude { get; init; } = [];
}
