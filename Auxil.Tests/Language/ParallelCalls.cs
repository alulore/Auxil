namespace Auxil.Tests.Language;

/// <summary>Runs a function on many threads and collects the distinct results.</summary>
internal static class ParallelCalls
{
	public static string[] Distinct(int count, Func<string> call) =>
		[
			.. Enumerable
				.Range(0, count)
				.AsParallel()
				.WithDegreeOfParallelism(8)
				.Select(_ => call())
				.Distinct(),
		];
}
