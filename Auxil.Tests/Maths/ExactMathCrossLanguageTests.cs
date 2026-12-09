using System.Globalization;
using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>
/// Checks ExactMath against the independent TypeScript implementation in tools/maths/reference.ts, which
/// runs the same algorithms on JavaScript numbers. The expected lines are that script's exact output:
/// result bits of a few samples, and hashes over thousands of samples and of special values.
/// </summary>
public sealed class ExactMathCrossLanguageTests
{
	private const int SAMPLES_SHOWN = 6;
	private const int HASH_SAMPLES = 20000;
	private const int HUGE_HASH_SAMPLES = 1500;
	private const ulong HASH_START = 0xCBF29CE484222325;

	private static readonly double[] _specials =
	[
		0.0,
		-0.0,
		1.0,
		-1.0,
		0.5,
		-0.5,
		2.0,
		3.0,
		-3.0,
		10.0,
		1e-300,
		1e-310,
		5e-324,
		709.78,
		710.0,
		-745.0,
		-746.0,
		1024.0,
		-1075.0,
		1e9,
		1e10,
		1e22,
		1e300,
		1.5707963267948966,
		3.141592653589793,
		double.MaxValue,
		double.PositiveInfinity,
		double.NegativeInfinity,
		double.NaN,
	];

	private static readonly string[] _expected =
	[
		"exp.0=2fda784b04ff748d",
		"exp.1=2d57e055c5b92eab",
		"exp.2=45204dd1dfdd5c1e",
		"exp.3=56207e79fa4b0506",
		"exp.4=402bc0a48d82e4c0",
		"exp.5=0fb16f7ff7ea37f2",
		"exp.hash=ccacd7437fa559c1",
		"exp.specials=a2e535c4af4ce362",
		"exp2.0=3002f5e24af2b228",
		"exp2.1=2d86756822840fc8",
		"exp2.2=45129010167a6c4e",
		"exp2.3=55e7b88bb34684a6",
		"exp2.4=402b0c0ac2d8c2ce",
		"exp2.5=1029a44e9a1860e9",
		"exp2.hash=b66b0f76683c2a2f",
		"exp2.specials=6683080544872cad",
		"log.0=c04a88fc39f46180",
		"log.1=403126dd3f7406ae",
		"log.2=3fe9bed6768d226f",
		"log.3=c060269e82cb9012",
		"log.4=c0672ba3ead9c530",
		"log.5=c0637a6d55224db6",
		"log.hash=3466af2f77f7ee75",
		"log.specials=c25dde6c203d622",
		"log2.0=c053241a6301bfd3",
		"log2.1=4038bead9683d4f4",
		"log2.2=3ff29248d2c46b22",
		"log2.3=c0674cfe9d8f634c",
		"log2.4=c070b6c626739492",
		"log2.5=c06c19e4c450012b",
		"log2.hash=e0c4d04868be298b",
		"log2.specials=17d644db4e572561",
		"sin.0=bfd1bdaec5907d8c",
		"sin.1=3fefb55e3e0fad76",
		"sin.2=bfea1a004b78dd68",
		"sin.3=bfce42f3ce70cd5b",
		"sin.4=bfbff2c1c8423a35",
		"sin.5=bfd2dd388b769ff7",
		"sin.hash=fab09260e484af7",
		"sin.specials=bb5961d63f4801be",
		"cos.0=bfeebef7e914da3b",
		"cos.1=bfc13d11a3616557",
		"cos.2=3fe2832b500654d4",
		"cos.3=bfef17c4a7c92640",
		"cos.4=3fefbff4d79624de",
		"cos.5=bfee940f4fdee711",
		"cos.hash=e7a77b576796cca9",
		"cos.specials=ff3a7d4bd5e76933",
		"tan.0=3fd276ec63ce34a8",
		"tan.1=c01d6e27605b6c64",
		"tan.2=bff68f29d840f6f2",
		"tan.3=3fcf24f9a250ec22",
		"tan.4=bfc01999b4ac8eb6",
		"tan.5=3fd3bdbd638c4683",
		"tan.hash=21bf4d9bc49c1cb4",
		"tan.specials=78170aeb313d0bcc",
		"sinHuge.0=bfee3f2efa423146",
		"sinHuge.1=3fd01c3b42a0aa99",
		"sinHuge.2=3fefe6dd007b553a",
		"sinHuge.3=bfcf7e7a4b62d7d5",
		"sinHuge.4=3fd93177c8e343ac",
		"sinHuge.5=3fefff8505805cf0",
		"sinHuge.hash=d73d47bb87f85cd7",
		"cosHuge.0=bfd4e4a2794a3f92",
		"cosHuge.1=bfeef83639d6da7c",
		"cosHuge.2=bfb40a0a51fdcd89",
		"cosHuge.3=3fef0428fbee0f91",
		"cosHuge.4=3fed6a99ea5f1013",
		"cosHuge.5=bf862dc67f97a312",
		"cosHuge.hash=8ab4900b82ad25eb",
		"tanHuge.0=400729c0a24fad3e",
		"tanHuge.1=bfd0a5740aae7d4a",
		"tanHuge.2=c02978b41b288c3d",
		"tanHuge.3=bfd03f193dafdc89",
		"tanHuge.4=3fdb67e9a930f03d",
		"tanHuge.5=c0571570404cb505",
		"tanHuge.hash=50819d471d3b71f6",
		"atan.0=bff911e7558d2309",
		"atan.1=bff91412f198b345",
		"atan.2=3ff8f029c8a5d4b2",
		"atan.3=3ff91654c4b71b66",
		"atan.4=3ff4f89008a9de47",
		"atan.5=bff91c9f6c1083ed",
		"atan.hash=cea95b3f732e2640",
		"atan.specials=eb1b782cf53f16ea",
		"atanWide.0=bef5a4d785269c71",
		"atanWide.1=3ff921faff0a2b4c",
		"atanWide.2=3d982642fea4a219",
		"atanWide.3=3fd18ebf2a0d9c85",
		"atanWide.4=3ff921fb54442d18",
		"atanWide.5=bec0b07fedeaa2e6",
		"atanWide.hash=3e5750a87ccf2fe7",
		"atanWide.specials=eb1b782cf53f16ea",
		"atan2.0=40088106d0e2bac6",
		"atan2.1=bfe1f7456040ea6f",
		"atan2.2=bff2f1101993e588",
		"atan2.3=3ff0267b4c146880",
		"atan2.4=4002c6c247ef2dca",
		"atan2.5=c003672c18971b09",
		"atan2.hash=84c0a5299bf97eb8",
		"atan2.specials=faec20e0352ad5d",
		"pow.0=3abd3cca834477df",
		"pow.1=474382cc1930b954",
		"pow.2=4202fd7ea88f2e16",
		"pow.3=463fc5df73bd9f3d",
		"pow.4=3d13c617ad48a3fd",
		"pow.5=3aa738f2afb1dcba",
		"pow.hash=2a18e5dcd12450f6",
		"pow.specials=3156b215765687d9",
		"powNegative.0=3c60332603bdedb6",
		"powNegative.1=c4b85255618e5256",
		"powNegative.2=4143fe6999fe820e",
		"powNegative.3=44011a2773f21a5d",
		"powNegative.4=3db19e12009bb5ab",
		"powNegative.5=3c587a20e20a2e97",
		"powNegative.hash=99bc1fcf9571292b",
		"powNegative.specials=3156b215765687d9",
	];

	[Fact]
	public void ReferenceOutput_MatchesTheTypeScriptImplementation() =>
		BuildLines().ShouldBe(_expected);

	private static List<string> BuildLines()
	{
		List<string> lines = [];
		AddUnary(lines, "exp", ExactMath.Exp, s => s.Between(-700, 700));
		AddUnary(lines, "exp2", ExactMath.Exp2, s => s.Between(-1000, 1000));
		AddUnary(lines, "log", ExactMath.Log, s => s.Scaled(-300, 300));
		AddUnary(lines, "log2", ExactMath.Log2, s => s.Scaled(-300, 300));
		AddUnary(lines, "sin", ExactMath.Sin, s => s.Between(-10000, 10000));
		AddUnary(lines, "cos", ExactMath.Cos, s => s.Between(-10000, 10000));
		AddUnary(lines, "tan", ExactMath.Tan, s => s.Between(-10000, 10000));
		AddUnary(lines, "sinHuge", ExactMath.Sin, s => s.Signed(s.Scaled(30, 1000)), true);
		AddUnary(lines, "cosHuge", ExactMath.Cos, s => s.Signed(s.Scaled(30, 1000)), true);
		AddUnary(lines, "tanHuge", ExactMath.Tan, s => s.Signed(s.Scaled(30, 1000)), true);
		AddUnary(lines, "atan", ExactMath.Atan, s => s.Between(-1000, 1000));
		AddUnary(lines, "atanWide", ExactMath.Atan, s => s.Signed(s.Scaled(-60, 60)));
		AddBinary(lines, "atan2", ExactMath.Atan2, s =>
			(s.Between(-100, 100), s.Between(-100, 100))
		);
		AddBinary(lines, "pow", ExactMath.Pow, s => (s.Between(0.01, 100), s.Between(-30, 30)));
		AddBinary(lines, "powNegative", ExactMath.Pow, s =>
			(-s.Between(0.01, 100), Math.Floor(s.Between(-20, 20)))
		);
		return lines;
	}

	private static void AddUnary(
		List<string> lines,
		string name,
		Func<double, double> function,
		Func<Stream, double> sample,
		bool huge = false
	)
	{
		Stream shown = new(0x1234);

		for (int i = 0; i < SAMPLES_SHOWN; i++)
		{
			lines.Add($"{name}.{i}={Hex(function(sample(shown)))}");
		}

		Stream stream = new(0x5678);
		ulong hash = HASH_START;
		int count = huge ? HUGE_HASH_SAMPLES : HASH_SAMPLES;

		for (int i = 0; i < count; i++)
		{
			hash = Fold(hash, function(sample(stream)));
		}

		lines.Add($"{name}.hash={hash:x}");

		if (huge)
		{
			return;
		}

		ulong specials = HASH_START;

		foreach (double x in _specials)
		{
			specials = Fold(specials, function(x));
		}

		lines.Add($"{name}.specials={specials:x}");
	}

	private static void AddBinary(
		List<string> lines,
		string name,
		Func<double, double, double> function,
		Func<Stream, (double, double)> sample
	)
	{
		Stream shown = new(0x9ABC);

		for (int i = 0; i < SAMPLES_SHOWN; i++)
		{
			(double a, double b) = sample(shown);
			lines.Add($"{name}.{i}={Hex(function(a, b))}");
		}

		Stream stream = new(0xDEF0);
		ulong hash = HASH_START;

		for (int i = 0; i < HASH_SAMPLES; i++)
		{
			(double a, double b) = sample(stream);
			hash = Fold(hash, function(a, b));
		}

		lines.Add($"{name}.hash={hash:x}");
		ulong specials = HASH_START;

		foreach (double a in _specials)
		{
			foreach (double b in _specials)
			{
				specials = Fold(specials, function(a, b));
			}
		}

		lines.Add($"{name}.specials={specials:x}");
	}

	private static string Hex(double x) =>
		double.IsNaN(x)
			? "nan"
			: BitConverter.DoubleToUInt64Bits(x).ToString("x16", CultureInfo.InvariantCulture);

	private static ulong Fold(ulong hash, double x)
	{
		ulong bits = double.IsNaN(x) ? 0x7FF8000000000000 : BitConverter.DoubleToUInt64Bits(x);
		return unchecked((hash ^ bits) * 1099511628211);
	}

	private sealed class Stream(ulong seed)
	{
		private ulong _state = seed;

		internal double Unit()
		{
			unchecked
			{
				_state += 0x9E3779B97F4A7C15;
				ulong z = _state;
				z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
				z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
				z ^= z >> 31;
				return (z >> 11) * (1.0 / 9007199254740992.0);
			}
		}

		internal double Between(double min, double max) => min + ((max - min) * Unit());

		internal double Scaled(double minExponent, double maxExponent)
		{
			double exponent = Math.Floor(minExponent + ((maxExponent - minExponent) * Unit()));
			return (1.0 + Unit()) * Math.ScaleB(1.0, (int)exponent);
		}

		internal double Signed(double value) => Unit() < 0.5 ? value : -value;
	}
}
