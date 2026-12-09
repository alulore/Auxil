using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>
/// Checks C# against the independent TypeScript implementation in tools/randomness/reference.ts.
/// The expected lines are that script's exact output.
/// </summary>
public sealed class CrossLanguageTests
{
	private static readonly string[] _expected =
	[
		"from.Porthkennack=18370148639450049945",
		"at.Porthkennack.maren.storm.12=13489827572952944080",
		"from.CafeFish=2697603192535276288",
		"at.text12=5592215011042999235",
		"at.num12=14773293282007630315",
		"at.neg1=8728902906338634546",
		"at.longMin=4336890641919574683",
		"at.mixed=13618020927993742157",
		"at.order.ab=9174153369396960094",
		"at.order.ba=9397848311183532719",
		"at.split.ab_c=4681624706903242363",
		"at.split.a_bc=10897830043140145310",
		"bits42.0=13679457532755275413",
		"bits42.1=2949826092126892291",
		"bits42.2=5139283748462763858",
		"double53.0=6679422623415661",
		"range1_7.0=5",
		"bell32.0=-9350362503",
		"double53.1=1440344771546334",
		"range1_7.1=1",
		"bell32.1=-6410525166",
		"double53.2=2509415892804083",
		"range1_7.2=2",
		"bell32.2=-2118884817",
		"double53.3=3100194365360476",
		"range1_7.3=3",
		"bell32.3=-7078302199",
		"double53.4=342545305733380",
		"range1_7.4=1",
		"bell32.4=-567335602",
		"double53.5=7820303284015131",
		"range1_7.5=6",
		"bell32.5=1518066856",
		"double53.6=1967219098035949",
		"range1_7.6=2",
		"bell32.6=-5240160699",
		"double53.7=7211450843255749",
		"range1_7.7=5",
		"bell32.7=2353899436",
		"double53.8=3061826600396719",
		"range1_7.8=3",
		"bell32.8=-1455139187",
		"double53.9=5570791207153646",
		"range1_7.9=4",
		"bell32.9=-7776575465",
		"double53.10=1845591626672995",
		"range1_7.10=2",
		"bell32.10=-165103394",
		"double53.11=4440451826885322",
		"range1_7.11=3",
		"bell32.11=-1055872401",
		"double53.12=4624261116323784",
		"range1_7.12=4",
		"bell32.12=-2431626209",
		"double53.13=4683863404641709",
		"range1_7.13=4",
		"bell32.13=-3434804109",
		"double53.14=5991223349239025",
		"range1_7.14=4",
		"bell32.14=6951130806",
		"double53.15=1832380564877190",
		"range1_7.15=2",
		"bell32.15=-3068427225",
		"double53.16=932913778420695",
		"range1_7.16=1",
		"bell32.16=-2652881787",
		"double53.17=4463055144407027",
		"range1_7.17=3",
		"bell32.17=170954387",
		"double53.18=841521507669261",
		"range1_7.18=1",
		"bell32.18=1626850935",
		"double53.19=6205477252050519",
		"range1_7.19=5",
		"bell32.19=-2010874499",
		"keyedRange.0=567",
		"keyedRange.1=578",
		"keyedRange.2=243",
		"keyedRange.3=-391",
		"keyedRange.4=-286",
		"hash.text.Maren=9056709099791345978",
		"hash.text.empty=17665956581633026203",
		"hash.number.42=7760072293395518107",
		"hash.number.neg1=7905036713375737238",
		"hash.two.Maren_mood=17468865964943906413",
		"hash.two.mood_Maren=515884628392442113",
		"hash.three.Maren_mood_calm=12194900557163029404",
		"hash.seedText.7_Maren=3440532712093620270",
		"hash.seedTextTwo.7_Maren_mood=14021340383591710976",
		"hash.seedTextNumber.7_Maren_12=391754952755317501",
		"hash.seedTextTextNumber.7_Maren_mood_12=16031826998986848212",
		"hash.combine.1_2=3209279177834883575",
		"hash.combine.2_1=629860853125232786",
		"hash.unit53.zero=0",
		"hash.pick7.zero=6",
		"hash.shortId1.zero=0",
		"hash.shortId6.zero=000000",
		"hash.shortId13.zero=0000000000000",
		"hash.unit53.max=9007199254740991",
		"hash.pick7.max=6",
		"hash.shortId1.max=z",
		"hash.shortId6.max=zzzzzz",
		"hash.shortId13.max=zzzzzzzzzzzzy",
		"hash.unit53.Maren=4422221240132493",
		"hash.pick7.Maren=1",
		"hash.shortId1.Maren=f",
		"hash.shortId6.Maren=fpqy9w",
		"hash.shortId13.Maren=fpqy9w8q3hmkm",
		"hash.unit53.Bram=3818483848671650",
		"hash.pick7.Bram=6",
		"hash.shortId1.Bram=d",
		"hash.shortId6.Bram=dj3j0t",
		"hash.shortId13.Bram=dj3j0trbhma3j",
		"hash.unit53.Isolde=426165402851236",
		"hash.pick7.Isolde=1",
		"hash.shortId1.Isolde=1",
		"hash.shortId6.Isolde=1gec5t",
		"hash.shortId13.Isolde=1gec5twyqmgh8",
	];

	[Fact]
	public void ReferenceOutput_MatchesTheTypeScriptImplementation() =>
		BuildLines().ShouldBe(_expected);

	private static List<string> BuildLines()
	{
		Seed porth = Seed.From("Porthkennack");
		Seed seven = new(7);
		Dice bits = new Seed(42).Dice();
		Dice doubles = new Seed(42).Dice();
		Dice ranges = new Seed(42).Dice();
		Dice bells = new Seed(42).Dice();
		Dice keyed = porth.At("maren", 12).Dice();

		List<string> lines =
		[
			$"from.Porthkennack={porth.Value}",
			$"at.Porthkennack.maren.storm.12={porth.At("maren", "storm", 12).Value}",
			$"from.CafeFish={Seed.From("Café \U0001F41F").Value}",
			$"at.text12={seven.At("12").Value}",
			$"at.num12={seven.At(12).Value}",
			$"at.neg1={seven.At(-1).Value}",
			$"at.longMin={seven.At(long.MinValue).Value}",
			$"at.mixed={Seed.From("world").At(["villager", 3, "hp", -250, "Café"]).Value}",
			$"at.order.ab={seven.At("a", 2).Value}",
			$"at.order.ba={seven.At(2, "a").Value}",
			$"at.split.ab_c={seven.At("ab", "c").Value}",
			$"at.split.a_bc={seven.At("a", "bc").Value}",
			.. Enumerable.Range(0, 3).Select(i => $"bits42.{i}={bits.Bits()}"),
		];

		foreach (int i in Enumerable.Range(0, 20))
		{
			lines.Add($"double53.{i}={(long)(doubles.Double() * 9007199254740992.0)}");
			lines.Add($"range1_7.{i}={ranges.Range(1, 7)}");
			lines.Add($"bell32.{i}={(long)(bells.Bell(0.0, 1.0) * 4294967296.0)}");
		}

		lines.AddRange(
			Enumerable.Range(0, 5).Select(i => $"keyedRange.{i}={keyed.Range(-1000, 1000)}")
		);
		lines.AddRange(HashLines());

		return lines;
	}

	private static List<string> HashLines()
	{
		ulong maren = StableHash.Of("Maren");
		List<string> lines =
		[
			$"hash.text.Maren={maren}",
			$"hash.text.empty={StableHash.Of("")}",
			$"hash.number.42={StableHash.Of(42)}",
			$"hash.number.neg1={StableHash.Of(-1)}",
			$"hash.two.Maren_mood={StableHash.Of("Maren", "mood")}",
			$"hash.two.mood_Maren={StableHash.Of("mood", "Maren")}",
			$"hash.three.Maren_mood_calm={StableHash.Of("Maren", "mood", "calm")}",
			$"hash.seedText.7_Maren={StableHash.Of(7UL, "Maren")}",
			$"hash.seedTextTwo.7_Maren_mood={StableHash.Of(7UL, "Maren", "mood")}",
			$"hash.seedTextNumber.7_Maren_12={StableHash.Of(7UL, "Maren", 12)}",
			$"hash.seedTextTextNumber.7_Maren_mood_12={StableHash.Of(7UL, "Maren", "mood", 12)}",
			$"hash.combine.1_2={StableHash.Combine(1UL, 2UL)}",
			$"hash.combine.2_1={StableHash.Combine(2UL, 1UL)}",
		];

		lines.AddRange(HashSampleLines("zero", 0UL));
		lines.AddRange(HashSampleLines("max", ulong.MaxValue));
		lines.AddRange(HashSampleLines("Maren", maren));
		lines.AddRange(HashSampleLines("Bram", StableHash.Of("Bram")));
		lines.AddRange(HashSampleLines("Isolde", StableHash.Of("Isolde")));

		return lines;
	}

	private static string[] HashSampleLines(string name, ulong hash) =>
		[
			$"hash.unit53.{name}={(long)(StableHash.ToUnit(hash) * 9007199254740992.0)}",
			$"hash.pick7.{name}={StableHash.Pick(Enumerable.Range(0, 7).ToArray(), hash)}",
			$"hash.shortId1.{name}={StableHash.ToShortId(hash, 1)}",
			$"hash.shortId6.{name}={StableHash.ToShortId(hash)}",
			$"hash.shortId13.{name}={StableHash.ToShortId(hash, 13)}",
		];
}
