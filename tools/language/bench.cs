#:project ../../Auxil/Auxil.csproj
#:property TieredCompilation=false

// Throughput of the text segmentation and similarity code. Run in Release:
//   dotnet run -c Release tools/language/bench.cs
using System.Diagnostics;
using System.Text;
using Auxil.Language;

const int ROUNDS = 5;
const string PARAGRAPH =
	"Mr. Smith went to the old well-known inn at 9.30, and it’s said he didn't pay. "
	+ "\"Is that so?\" asked Dr. Jones. The innkeeper shrugged: rock-n-roll was playing, 1,000 people cheered! "
	+ "Nobody noticed the cat, e.g. the grey one by the door... It purred; the fire crackled.\n";

StringBuilder builder = new();

while (builder.Length < 1_000_000)
{
	builder.Append(PARAGRAPH);
}

string text = builder.ToString();
ILanguage english = Languages.English;
int words = english.CountWords(text);
const string LEFT =
	"The old blacksmith mends the broken swords for the village guards every single morning before sunrise";
const string RIGHT =
	"Every morning the village guards bring their broken swords to the old blacksmith for mending";
int sink = 0;

Console.WriteLine(
	$"{text.Length / 1000} thousand characters, {words} words, {english.CountSentences(text)} sentences"
);
Report("WordRanges (span, no allocation)", words, () =>
{
	WordRangeEnumerator ranges = english.WordRanges(text);

	while (ranges.MoveNext())
	{
		sink += ranges.Current.End.Value;
	}
});
Report("Words (strings)", words, () => sink += english.Words(text).Count);
Report("CountWords", words, () => sink += english.CountWords(text));
Report("Sentences", words, () => sink += english.Sentences(text).Count);
Report("CapitalizeSentences", words, () => sink += english.CapitalizeSentences(text).Length);
Report("WordFrequency", words, () => sink += english.WordFrequency(text).Count);
Report(
	"Similarity of two 15-word lines",
	1,
	() => sink += (int)english.Similarity(LEFT, RIGHT),
	20_000
);
Console.WriteLine($"(sink {sink})");

void Report(string name, int units, Action action, int repeat = 1)
{
	for (int i = 0; i < 2; i++)
	{
		Run(action, repeat);
	}

	double best = double.MaxValue;

	for (int round = 0; round < ROUNDS; round++)
	{
		best = Math.Min(best, Run(action, repeat));
	}

	double perSecond = units * repeat / best;
	string unit = units == 1 ? "calls" : "words";
	Console.WriteLine(
		$"{name, -36} {best * 1000 / repeat, 10:F3} ms per run   {perSecond, 14:N0} {unit}/second"
	);
}

double Run(Action action, int repeat)
{
	Stopwatch watch = Stopwatch.StartNew();

	for (int i = 0; i < repeat; i++)
	{
		action();
	}

	return watch.Elapsed.TotalSeconds;
}
