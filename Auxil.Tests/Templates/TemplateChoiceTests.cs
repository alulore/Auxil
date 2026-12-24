using Auxil.Randomness;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for choices rolled with dice and drawn from bags.</summary>
public sealed class TemplateChoiceTests
{
	private const string GREETING = "{Grand|Lovely|Fine} day, {name}";

	[Fact]
	public void Render()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse(GREETING, schema);

		Should.Throw<InvalidOperationException>(() => template.Render(TemplateKit.Values(schema)));

		TemplateSchema schema2 = TemplateKit.Schema();
		Template template2 = Template.Parse(GREETING, schema2);
		TemplateValues values = TemplateKit.Values(schema2);

		string[] first = RenderMany(template2, values, new Dice(new Seed(7)), 20);
		string[] second = RenderMany(template2, values, new Dice(new Seed(7)), 20);

		first.ShouldBe(second);

		TemplateSchema schema3 = TemplateKit.Schema();
		Template template3 = Template.Parse(GREETING, schema3);

		string[] texts = RenderMany(
			template3,
			TemplateKit.Values(schema3),
			new Dice(new Seed(3)),
			200
		);

		texts
			.Distinct()
			.Order()
			.ShouldBe(["Fine day, Jory", "Grand day, Jory", "Lovely day, Jory"]);

		Cases.Each(
			(string text, string first2, string second2) =>
			{
				TemplateSchema schema4 = TemplateKit.Schema();
				Template template4 = Template.Parse(text, schema4);
				TemplateValues values2 = TemplateKit.Values(schema4);

				string[] texts2 = RenderMany(template4, values2, new Dice(new Seed(11)), 100);

				texts2.ShouldContain(first2);
				texts2.ShouldContain(second2);
			},
			[
				("{Hi {name}|Hey}", "Hi Jory", "Hey"),
				("{a|{b|c}}", "A", "B"),
				("Well{, {name}| then}.", "Well, Jory.", "Well then."),
				("{[x {name}]|y}", "X Jory", "Y"),
			]
		);
	}

	[Fact]
	public void ChoiceCount_CountsNestedChoices() =>
		Template.Parse("{a|{b|c}} {d|e}", TemplateKit.Schema()).ChoiceCount.ShouldBe(3);

	[Fact]
	public void Render_BagsDoNotRepeatUntilEveryOptionIsUsed()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{Alpha|Beta|Gamma|Delta}", schema, "greeting");
		BagSet<string, int> bags = new(new Seed(5));

		string[] firstRound = RenderMany(template, TemplateKit.Values(schema), bags, 4);
		string[] secondRound = RenderMany(template, TemplateKit.Values(schema), bags, 4);

		(firstRound.Distinct().Count(), secondRound.Distinct().Count()).ShouldBe((4, 4));

		TemplateSchema schema2 = TemplateKit.Schema();
		Template template2 = Template.Parse("{A|B} {C|D}", schema2, "greeting");
		BagSet<string, int> bags2 = new(new Seed(5));

		template2.Render(TemplateKit.Values(schema2), bags2);

		(bags2.Contains("greeting#0"), bags2.Contains("greeting#1")).ShouldBe((true, true));

		TemplateSchema schema3 = TemplateKit.Schema();
		Template one = Template.Parse("{A|B|C}", schema3, "one");
		Template two = Template.Parse("{A|B|C}", schema3, "two");
		BagSet<string, int> bags3 = new(new Seed(5));

		one.Render(TemplateKit.Values(schema3), bags3);
		two.Render(TemplateKit.Values(schema3), bags3);

		bags3.Count.ShouldBe(2);
	}

	private static string[] RenderMany(
		Template template,
		TemplateValues values,
		Dice dice,
		int count
	) => [.. Enumerable.Range(0, count).Select(_ => template.Render(values, dice))];

	private static string[] RenderMany(
		Template template,
		TemplateValues values,
		BagSet<string, int> bags,
		int count
	) => [.. Enumerable.Range(0, count).Select(_ => template.Render(values, bags))];
}
