namespace Auxil.Common.Text;

internal static class Suggest
{
	private const double MIN_PERCENT = 50;

	internal static string? Closest(string word, IEnumerable<string> candidates)
	{
		FuzzySearch search = new(candidates.Where(candidate => candidate != word));
		FuzzySearchResult? best = search
			.FindMatches(word, new FuzzySearchOptions { MaxResults = 1 })
			.FirstOrDefault();

		return best is not null && best.ScorePercentage >= MIN_PERCENT ? best.Text : null;
	}

	internal static string? Hint(string word, IEnumerable<string> candidates)
	{
		string? closest = Closest(word, candidates);

		return closest is null ? null : $"Did you mean '{closest}'?";
	}
}
