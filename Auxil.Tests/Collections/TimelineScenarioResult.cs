namespace Auxil.Tests.Collections;

/// <summary>What a random timeline scenario found: the first difference from the oracle, and how many items were pending at most.</summary>
/// <param name="Problem">An empty text when the timeline and the oracle always agreed.</param>
/// <param name="PeakCount">The most items that were pending at one moment.</param>
internal sealed record TimelineScenarioResult(string Problem, int PeakCount);
