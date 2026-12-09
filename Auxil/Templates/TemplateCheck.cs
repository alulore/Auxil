namespace Auxil.Templates;

/// <summary>
/// Renders every template with every important input combination and lints the output, so mistakes
/// such as a template that renders empty for one flag value are found at load time, not in game.
/// </summary>
[PublicAPI]
public static class TemplateCheck
{
	/// <summary>Checks every valid template in the library. Templates with errors are skipped.</summary>
	/// <param name="library">The library to check. It is validated first if needed.</param>
	/// <param name="options">Limits and sampling; defaults are used when null.</param>
	/// <returns>The problems found, one per template, code and message, with the first input that caused each.</returns>
	public static IReadOnlyList<TemplateCheckIssue> Run(
		TemplateLibrary library,
		TemplateCheckOptions? options = null
	)
	{
		ArgumentNullException.ThrowIfNull(library);

		TemplateCheckOptions settings = options ?? new TemplateCheckOptions();
		List<TemplateCheckIssue> issues = [];

		foreach (string name in library.Names)
		{
			if (library.TryGet(name, out Template? template))
			{
				issues.AddRange(new TemplateChecker(name, template, settings).Run());
			}
		}

		return issues;
	}
}
