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
			.Noun("noun")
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
		Pronouns(new TemplateValues(schema), schema.Language)
			.Noun("noun", NounFor(schema.Language))
			.Set("item", "old lantern")
			.Set("wolf", "wolf")
			.Set("tag", "tag")
			.SetProperty("tag", "obj", "tagged")
			.Set("count", 3)
			.Set("n", 21)
			.Set("tie", "none");

	internal static Noun NounFor(ILanguage language) =>
		language switch
		{
			French => new Noun("loup", Gender.Masculine),
			German => new Noun("Wolf", Gender.Masculine, "Wölfe"),
			Japanese => new Noun("猫", Counter: "匹"),
			Chinese => new Noun("猫", Counter: "只"),
			_ => new Noun("wolf"),
		};

	internal static TemplateValues Pronouns(TemplateValues values, ILanguage language)
	{
		PronounCatalog? catalog = PersonMembers.CatalogOf(language);

		return catalog is null
			? values
				.Person("target", "Maren", Languages.English.Pronouns.She)
				.Person("other", "Jory", Languages.English.Pronouns.He)
			: values.Person("target", "Maren", catalog.She).Person("other", "Jory", catalog.He);
	}

	internal static TemplateValues SetPerson(
		TemplateValues values,
		string slot,
		string name,
		bool masculine = true
	)
	{
		PronounCatalog? catalog = PersonMembers.CatalogOf(values.Schema.Language);

		return catalog is null
			? values.Person(
				slot,
				name,
				masculine ? Languages.English.Pronouns.He : Languages.English.Pronouns.She
			)
			: values.Person(slot, name, masculine ? catalog.He : catalog.She);
	}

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

	internal static string RenderTidy(
		string text,
		Action<TemplateValues>? change = null,
		ILanguage? language = null
	)
	{
		TemplateSchema schema = Schema(language).WithTidy(TemplateTidy.Default);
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
