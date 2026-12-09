namespace Auxil.Templates;

/// <summary>Thrown when a template has errors. Holds every error found, not only the first.</summary>
[PublicAPI]
public sealed class TemplateException : Exception
{
	/// <summary>Creates the exception from the problems found.</summary>
	/// <param name="errors">Every problem found, warnings included.</param>
	public TemplateException(IReadOnlyList<TemplateError> errors)
		: base(Describe(errors))
	{
		Errors = errors;
	}

	/// <summary>Every problem found, warnings included.</summary>
	public IReadOnlyList<TemplateError> Errors { get; }

	private static string Describe(IReadOnlyList<TemplateError> errors) =>
		string.Join(Environment.NewLine, errors.Select(error => error.ToString()));
}
