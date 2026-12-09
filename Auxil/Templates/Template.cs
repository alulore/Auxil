using System.Diagnostics.CodeAnalysis;
using Auxil.Randomness;

namespace Auxil.Templates;

/// <summary>
/// A parsed and checked template. Parsing finds every mistake up front, so rendering never fails
/// because of the template text. Immutable apart from <see cref="Tidy" />.
/// </summary>
[PublicAPI]
public sealed class Template
{
	internal Template(
		TemplateProgram program,
		TemplateSchema schema,
		string? source,
		IReadOnlyList<TemplateError> warnings
	)
	{
		Program = program;
		Schema = schema;
		Source = source;
		Warnings = warnings;
		Tidy = schema.Tidy;
	}

	/// <summary>The schema the template was parsed against.</summary>
	public TemplateSchema Schema { get; }

	/// <summary>The template name or file it came from, if one was given.</summary>
	public string? Source { get; }

	/// <summary>Problems that did not stop the template from parsing, such as unreachable branches.</summary>
	public IReadOnlyList<TemplateError> Warnings { get; }

	/// <summary>The clean-ups applied to the rendered text. Starts as the schema's setting.</summary>
	public TemplateTidy Tidy { get; set; }

	/// <summary>How many choices the template holds, snippets included.</summary>
	public int ChoiceCount => Program.Choices.Length;

	internal TemplateProgram Program { get; }

	/// <summary>Parses a template, throwing a <see cref="TemplateException" /> that holds every error.</summary>
	/// <param name="text">The template text.</param>
	/// <param name="schema">The names the template may use.</param>
	/// <param name="source">A name or file shown in error messages.</param>
	public static Template Parse(string text, TemplateSchema schema, string? source = null)
	{
		if (
			TryParse(
				text,
				schema,
				out Template? template,
				out IReadOnlyList<TemplateError> errors,
				source
			)
		)
		{
			return template;
		}

		throw new TemplateException(errors);
	}

	/// <summary>Parses a template without throwing on bad text.</summary>
	/// <param name="text">The template text.</param>
	/// <param name="schema">The names the template may use.</param>
	/// <param name="template">The template, or null when there are errors.</param>
	/// <param name="errors">Every problem found, warnings included.</param>
	/// <param name="source">A name or file shown in error messages.</param>
	/// <returns>True when the template has no errors. Warnings may still be listed.</returns>
	public static bool TryParse(
		string text,
		TemplateSchema schema,
		[NotNullWhen(true)] out Template? template,
		out IReadOnlyList<TemplateError> errors,
		string? source = null
	)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(schema);

		Diagnostics diagnostics = new(text, source);
		List<Node> nodes = TemplateParser.Parse(text, schema, diagnostics, false);
		List<TemplateError> found = [.. diagnostics.Errors];
		TemplateProgram program = TemplateCompiler.Compile(
			nodes,
			source ?? "template",
			source,
			_ => null,
			found
		);
		errors = Order(found);
		template = errors.Any(error => error.Severity == TemplateSeverity.Error)
			? null
			: new Template(program, schema, source, errors);

		return template is not null;
	}

	internal static List<TemplateError> Order(List<TemplateError> errors) =>
		[.. errors.OrderBy(error => error.Line).ThenBy(error => error.Column)];

	/// <summary>Renders a template that has no choices.</summary>
	/// <param name="values">The values to render with.</param>
	/// <exception cref="InvalidOperationException">The template holds choices; pass dice or bags.</exception>
	public string Render(TemplateValues values)
	{
		if (Program.Choices.Length > 0)
		{
			throw new InvalidOperationException(
				"This template has choices. Use Render(values, dice) or Render(values, bags)."
			);
		}

		ArgumentNullException.ThrowIfNull(values);

		return RenderCore(values, null, null, null, null);
	}

	/// <summary>Renders the template, rolling every choice with the dice.</summary>
	/// <param name="values">The values to render with.</param>
	/// <param name="dice">The dice that picks each choice's option.</param>
	public string Render(TemplateValues values, Dice dice)
	{
		ArgumentNullException.ThrowIfNull(values);
		ArgumentNullException.ThrowIfNull(dice);

		return RenderCore(values, dice, null, null, null);
	}

	/// <summary>
	/// Renders the template, picking each choice's option from a bag so options do not repeat until
	/// all have been used. The bag key is the template source and the choice number.
	/// </summary>
	/// <param name="values">The values to render with.</param>
	/// <param name="bags">The bags that remember what was used.</param>
	public string Render(TemplateValues values, BagSet<string, int> bags)
	{
		ArgumentNullException.ThrowIfNull(values);
		ArgumentNullException.ThrowIfNull(bags);

		return RenderCore(values, null, bags, null, null);
	}

	internal string RenderForCheck(TemplateValues values, int[] forced, bool[] hits) =>
		RenderCore(values, null, null, forced, hits);

	private string RenderCore(
		TemplateValues values,
		Dice? dice,
		BagSet<string, int>? bags,
		int[]? forced,
		bool[]? hits
	)
	{
		if (!ReferenceEquals(values.Schema, Schema))
		{
			throw new ArgumentException(
				"The values were made for a different schema.",
				nameof(values)
			);
		}

		System.Text.StringBuilder builder = StringBuilderCache.Rent();

		try
		{
			TemplateRunner.Run(Program, values, builder, dice, bags, forced, hits);

			return TemplateTidier.Finish(builder, Tidy, Schema.Language);
		}
		finally
		{
			StringBuilderCache.Return(builder);
		}
	}
}
