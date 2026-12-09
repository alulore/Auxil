namespace Auxil.Conditions;

/// <summary>Thrown by <see cref="Condition.Parse" /> when the text has errors. It holds every one.</summary>
[PublicAPI]
public sealed class ConditionException : Exception
{
	/// <summary>Creates the exception from the problems found.</summary>
	/// <param name="errors">Every problem, warnings included.</param>
	public ConditionException(IReadOnlyList<ConditionError> errors)
		: base(Describe(errors))
	{
		Errors = errors;
	}

	/// <summary>Every problem found, warnings included, in text order.</summary>
	public IReadOnlyList<ConditionError> Errors { get; }

	private static string Describe(IReadOnlyList<ConditionError> errors) =>
		string.Join(Environment.NewLine, errors.Select(error => error.ToString()));
}
