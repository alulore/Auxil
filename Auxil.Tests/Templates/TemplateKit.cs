using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Shared schema and helpers for the template tests.</summary>
internal static class TemplateKit
{
	internal static TemplateSchema Schema() =>
		new TemplateSchema()
			.Text("name")
			.Text("target", "obj", "poss")
			.Flag("tired")
			.Flag("angry")
			.Number("mood", 0, 1)
			.Number("level")
			.OneOf("tie", "none", "friend", "lover")
			.Transform("suffix", 1, (value, args) => value + args[0])
			.Transform("exclaim", (value, _) => value + "!");

	internal static TemplateValues Values(TemplateSchema schema) =>
		new TemplateValues(schema)
			.Set("name", "Jory")
			.Set("target", "Maren")
			.SetProperty("target", "obj", "her")
			.SetProperty("target", "poss", "her")
			.Set("tired", false)
			.Set("angry", false)
			.Set("mood", 0.5)
			.Set("level", 3)
			.Set("tie", "friend");

	internal static string Render(string text, Action<TemplateValues>? change = null)
	{
		TemplateSchema schema = Schema();
		TemplateValues values = Values(schema);
		change?.Invoke(values);

		return Template.Parse(text, schema).Render(values);
	}

	internal static string RenderPlain(string text)
	{
		TemplateSchema schema = Schema().WithTidy(TemplateTidy.None);

		return Template.Parse(text, schema).Render(Values(schema));
	}

	internal static IReadOnlyList<TemplateError> Errors(string text)
	{
		Template.TryParse(text, Schema(), out _, out IReadOnlyList<TemplateError> errors);

		return errors;
	}

	internal static TemplateError FirstError(string text) => Errors(text)[0];
}
