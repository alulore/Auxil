namespace Auxil.Saves;

/// <summary>Thrown when a <see cref="SchemaAdapter" /> cannot read some JSON, such as a save made by a newer version.</summary>
[PublicAPI]
public sealed class SchemaException : Exception
{
	/// <summary>Creates the exception from the problem found.</summary>
	/// <param name="problem">The problem found.</param>
	public SchemaException(SchemaProblem problem)
		: base(problem?.ToString())
	{
		ArgumentNullException.ThrowIfNull(problem);

		Problem = problem;
	}

	/// <summary>The problem found.</summary>
	public SchemaProblem Problem { get; }
}
