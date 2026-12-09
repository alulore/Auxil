using Auxil.Common.Text;

namespace Auxil.Data;

/// <summary>Finds the key that a misspelt key was most likely meant to be.</summary>
/// <remarks>The templates have their own copy of this rule; the two could be unified later.</remarks>
internal static class DidYouMean
{
	private const double MIN_PERCENT = 50;

	internal static string? Closest(string key, IReadOnlyList<string> sortedKeys)
	{
		FuzzySearch search = new(sortedKeys.Where(candidate => candidate != key));
		FuzzySearchResult? best = search
			.FindMatches(key, new FuzzySearchOptions { MaxResults = 1 })
			.FirstOrDefault();

		return best is not null && best.ScorePercentage >= MIN_PERCENT ? best.Text : null;
	}

	internal static string? Hint(string key, IReadOnlyList<string> sortedKeys)
	{
		string? closest = Closest(key, sortedKeys);

		return closest is null ? null : $"Did you mean '{closest}'?";
	}
}
