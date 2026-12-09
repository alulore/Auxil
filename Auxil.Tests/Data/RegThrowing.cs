using Auxil.Common;

namespace Auxil.Tests.Data;

/// <summary>A definition type whose setter rejects values, to test that exceptions from definitions are reported with a position.</summary>
[IdKind("throwing")]
internal sealed class RegThrowing
{
	public Id<RegThrowing> Id { get; init; }

	public int Level
	{
		get;
		init =>
			field =
				value > 3 ? throw new ArgumentException("level too high", nameof(value)) : value;
	}
}
