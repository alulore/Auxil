using Auxil.Common.Text;

namespace Auxil.Conditions;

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
}
