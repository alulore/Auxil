namespace Auxil.Formulas;

/// <summary>
/// Thrown by <see cref="Formula.Parse" /> when the text has errors. It holds every unknown name and wrong call, and
/// the first syntax error, since that stops parsing.
/// </summary>
[PublicAPI]
public sealed class FormulaException : Exception
{
	/// <summary>Creates the exception from the problems found.</summary>
	/// <param name="errors">The problems found.</param>
	public FormulaException(IReadOnlyList<FormulaError> errors)
		: base(string.Join(Environment.NewLine, errors))
	{
		Errors = errors;
	}

	/// <summary>The problems found, in text order.</summary>
	public IReadOnlyList<FormulaError> Errors { get; }
}
