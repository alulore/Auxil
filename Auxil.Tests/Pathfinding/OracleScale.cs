namespace Auxil.Tests.Pathfinding;

/// <summary>
/// How many random worlds each oracle test builds. The default is a small sample of every world
/// kind so the suite stays quick; set the environment variable <c>AUXIL_ORACLE_FULL</c> to any
/// value to run the full sweep each test asks for.
/// </summary>
internal static class OracleScale
{
	private const int SAMPLE_DIVISOR = 25;
	private const int MINIMUM_WORLDS = 3;
	private static readonly bool _full =
		Environment.GetEnvironmentVariable("AUXIL_ORACLE_FULL") is not null;

	/// <summary>The number of worlds to build when a test asks for <paramref name="requested"/>.</summary>
	public static int Worlds(int requested) =>
		_full
			? requested
			: Math.Min(requested, Math.Max(MINIMUM_WORLDS, requested / SAMPLE_DIVISOR));
}
