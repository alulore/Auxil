#:project ../../Auxil/Auxil.csproj

using System.Diagnostics;
using Auxil.Conditions;

ConditionSchema schema = new ConditionSchema()
	.Flag("busy")
	.Number("hunger", 0, 1)
	.Function(
		"knows",
		static (_, arguments) => arguments[0].Text == "rumour",
		ConditionArg.OneOf("rumour", "secret")
	);
Condition rule = Condition.Parse(
	"hunger > 0.6 and not busy and knows(rumour) and hunger <= 1",
	schema
);
ConditionValues values = new ConditionValues(schema).Set("hunger", 0.7).Set("busy", false);

const int RUNS = 20_000_000;
int hits = 0;

for (int i = 0; i < 1_000_000; i++)
{
	hits += rule.Check(values) ? 1 : 0;
}

Stopwatch watch = Stopwatch.StartNew();

for (int i = 0; i < RUNS; i++)
{
	hits += rule.Check(values) ? 1 : 0;
}

watch.Stop();
Console.WriteLine(
	$"4-clause rule: {watch.Elapsed.TotalMilliseconds * 1_000_000 / RUNS:F1} ns per check ({hits} true)"
);
