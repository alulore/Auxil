namespace Auxil.Conditions;

/// <summary>
/// Thrown by <see cref="Condition.Parse" /> when the text has errors. It holds every unknown slot, function and
/// value, and the first other error, since a syntax error or a type mismatch stops parsing.
/// </summary>
[PublicAPI]
public sealed class ConditionException : Exception
{
	/// <summary>Creates the exception from the problems found.</summary>
	/// <param name="errors">The problems found, warnings included.</param>
	public ConditionException(IReadOnlyList<ConditionError> errors)
		: base(Describe(errors))
	{
		Errors = errors;
	}

	/// <summary>
	/// The problems found, warnings included, in text order: every unknown slot, function and value, and the first
	/// other error.
	/// </summary>
	public IReadOnlyList<ConditionError> Errors { get; }

	private static string Describe(IReadOnlyList<ConditionError> errors) =>
		string.Join(Environment.NewLine, errors.Select(error => error.ToString()));
}
