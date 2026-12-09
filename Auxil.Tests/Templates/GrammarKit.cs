using Auxil.Language;
using Auxil.Templates;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Templates;

/// <summary>Shared schema and helpers for the grammar template tests.</summary>
internal static class GrammarKit
{
	internal static TemplateSchema Schema(ILanguage? language = null) =>
		new TemplateSchema(language)
			.Person("target")
			.Person("other")
			.Text("item")
			.Text("wolf")
			.Text("tag", "obj")
			.Number("count")
			.Number("n")
			.OneOf("tie", "none", "lover")
			.WithTidy(TemplateTidy.None);

	internal static IReadOnlyList<string> Valid(TemplateSchema schema, string slot) =>
		[
			.. schema.TryGetSlot(slot, out SlotInfo? info)
				? TemplateMembers.Valid(schema, info, true)
				: [],
		];

	internal static TemplateValues Values(TemplateSchema schema) =>
		new TemplateValues(schema)
			.Person("target", "Maren", Languages.English.Pronouns.She)
			.Person("other", "Jory", Languages.English.Pronouns.He)
			.Set("item", "old lantern")
			.Set("wolf", "wolf")
			.Set("tag", "tag")
			.SetProperty("tag", "obj", "tagged")
			.Set("count", 3)
			.Set("n", 21)
			.Set("tie", "none");

	internal static string Render(
		string text,
		Action<TemplateValues>? change = null,
		ILanguage? language = null
	)
	{
		TemplateSchema schema = Schema(language);
		TemplateValues values = Values(schema);
		change?.Invoke(values);

		return Template.Parse(text, schema).Render(values);
	}

	internal static string RenderTidy(string text, Action<TemplateValues>? change = null)
	{
		TemplateSchema schema = Schema().WithTidy(TemplateTidy.Default);
		TemplateValues values = Values(schema);
		change?.Invoke(values);

		return Template.Parse(text, schema).Render(values);
	}

	internal static IReadOnlyList<TemplateError> Errors(string text, ILanguage? language = null)
	{
		Template.TryParse(text, Schema(language), out _, out IReadOnlyList<TemplateError> errors);

		return errors;
	}
}
