using Auxil.Randomness;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for choices rolled with dice and drawn from bags.</summary>
public sealed class TemplateChoiceTests
{
	private const string GREETING = "{Grand|Lovely|Fine} day, {name}";

	[Fact]
	public void Render_WithoutDiceThrowsWhenTheTemplateHasChoices()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse(GREETING, schema);

		Should.Throw<InvalidOperationException>(() => template.Render(TemplateKit.Values(schema)));
	}

	[Fact]
	public void Render_SameSeedGivesSameText()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse(GREETING, schema);
		TemplateValues values = TemplateKit.Values(schema);

		string[] first = RenderMany(template, values, new Dice(new Seed(7)), 20);
		string[] second = RenderMany(template, values, new Dice(new Seed(7)), 20);

		first.ShouldBe(second);
	}

	[Fact]
	public void Render_DiceReachesEveryOption()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse(GREETING, schema);

		string[] texts = RenderMany(
			template,
			TemplateKit.Values(schema),
			new Dice(new Seed(3)),
			200
		);

		texts
			.Distinct()
			.Order()
			.ShouldBe(["Fine day, Jory", "Grand day, Jory", "Lovely day, Jory"]);
	}

	[Theory]
	[InlineData("{Hi {name}|Hey}", "Hi Jory", "Hey")]
	[InlineData("{a|{b|c}}", "A", "B")]
	[InlineData("Well{, {name}| then}.", "Well, Jory.", "Well then.")]
	[InlineData("{[x {name}]|y}", "X Jory", "Y")]
	public void Render_OptionsMayHoldSlotsOptionalsAndChoices(
		string text,
		string first,
		string second
	)
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse(text, schema);
		TemplateValues values = TemplateKit.Values(schema);

		string[] texts = RenderMany(template, values, new Dice(new Seed(11)), 100);

		texts.ShouldContain(first);
		texts.ShouldContain(second);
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
	}

	[Fact]
	public void Render_BagKeyIsSourceAndChoiceNumber()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{A|B} {C|D}", schema, "greeting");
		BagSet<string, int> bags = new(new Seed(5));

		template.Render(TemplateKit.Values(schema), bags);

		(bags.Contains("greeting#0"), bags.Contains("greeting#1")).ShouldBe((true, true));
	}

	[Fact]
	public void Render_TemplatesWithDifferentSourcesDoNotShareBags()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template one = Template.Parse("{A|B|C}", schema, "one");
		Template two = Template.Parse("{A|B|C}", schema, "two");
		BagSet<string, int> bags = new(new Seed(5));

		one.Render(TemplateKit.Values(schema), bags);
		two.Render(TemplateKit.Values(schema), bags);

		bags.Count.ShouldBe(2);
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
