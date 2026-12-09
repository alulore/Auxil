#:project ../../Auxil/Auxil.csproj

using System.Diagnostics;
using Auxil.Randomness;
using Auxil.Templates;

TemplateSchema schema = new TemplateSchema().Text("name").Text("target", "obj").Flag("tired");

TemplateValues values = new TemplateValues(schema)
	.Set("name", "Jory")
	.Set("target", "Maren")
	.SetProperty("target", "obj", "her")
	.Set("tired", false);

Template plain = Template.Parse(
	"{name} walked over to {target} and {if tired}yawned loudly{else}smiled warmly{end} before slowly heading back home again tonight.",
	schema
);
Template withChoice = Template.Parse(
	"{Hello|Hi|Hey} {name}, {if tired}you look worn out{else}nice to see you{end}[ and {target.obj} friends], friend.",
	schema,
	"bench"
);
Template noTidy = Template.Parse(
	"{name} walked over to {target} and {if tired}yawned loudly{else}smiled warmly{end} before slowly heading back home again tonight.",
	schema
);
noTidy.Tidy = TemplateTidy.None;

Dice dice = new(new Seed(1));
BagSet<string, int> bags = new(new Seed(1));

Console.WriteLine($"words in the plain template: {plain.Render(values).Split(' ').Length}");
Console.WriteLine(plain.Render(values));
Time("plain (3 slots, 1 condition, tidy on)", () => plain.Render(values));
Time("same, tidy off", () => noTidy.Render(values));
Time("choice with dice", () => withChoice.Render(values, dice));
Time("choice with bags", () => withChoice.Render(values, bags));
Time("parse a small template", () =>
	Template.Parse("{name} met {target}[ and {target.obj}] {if tired}slowly{end}", schema).Source
	?? ""
);

static void Time(string label, Func<string> work)
{
	const int ROUNDS = 5;
	const int PER_ROUND = 400_000;
	int sink = 0;

	for (int i = 0; i < PER_ROUND; i++)
	{
		sink += work().Length;
	}

	double best = double.MaxValue;

	for (int round = 0; round < ROUNDS; round++)
	{
		Stopwatch watch = Stopwatch.StartNew();

		for (int i = 0; i < PER_ROUND; i++)
		{
			sink += work().Length;
		}

		best = Math.Min(best, watch.Elapsed.TotalNanoseconds / PER_ROUND);
	}

	Console.WriteLine($"{label, -42} {best, 9:F0} ns/render   (sink {sink})");
}
