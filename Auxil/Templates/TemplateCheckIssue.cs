namespace Auxil.Templates;

/// <summary>A problem the render check found in a template's output.</summary>
/// <param name="Template">The template name.</param>
/// <param name="Code">A stable short code such as <c>C004</c>.</param>
/// <param name="Message">What is wrong, in plain English.</param>
/// <param name="Input">The first input combination that showed the problem.</param>
/// <param name="Output">What the template rendered for that input. Empty for problems without one.</param>
/// <param name="Count">How many combinations showed the same problem.</param>
[PublicAPI]
public sealed record TemplateCheckIssue(
	string Template,
	string Code,
	string Message,
	string Input,
	string Output,
	int Count
)
{
	/// <summary>Formats the issue on one line, with the input and output that triggered it.</summary>
	public override string ToString() =>
		$"{Template}: {Code}: {Message} [input: {Input}] [output: \"{Output}\"] ({Count}x)";
}
