using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for seeds: keyed derivation, golden values and single-roll parity with dice.</summary>
public sealed class SeedTests
{
	[Fact]
	public void SplitMix64ReferenceVector_IsReproduced()
	{
		Dice dice = new Seed(1234567).Dice();

		ulong[] actual = [dice.Bits(), dice.Bits(), dice.Bits(), dice.Bits(), dice.Bits()];

		actual.ShouldBe([
			6457827717110365317UL,
			3203168211198807973UL,
			9817491932198370423UL,
			4593380528125082431UL,
			16408922859458223821UL,
		]);
	}

	[Fact]
	public void GoldenValues_BreakEverySavedWorldIfChanged()
	{
		Seed.From("Porthkennack").Value.ShouldBe(18370148639450049945UL);
		Seed.From("Porthkennack").At("maren", "storm", 12).Value.ShouldBe(13489827572952944080UL);

		Dice dice = new Seed(42).Dice();
		ulong[] bits = [dice.Bits(), dice.Bits(), dice.Bits()];
		bits.ShouldBe([13679457532755275413UL, 2949826092126892291UL, 5139283748462763858UL]);
		new Seed(42).Double().ShouldBe(0.7415648787718233);
	}

	[Fact]
	public void Fresh_GivesDifferentSeedsEachTime() => Seed.Fresh().ShouldNotBe(Seed.Fresh());

	[Fact]
	public void At_SplitsTextBoundaries()
	{
		Seed seed = new(7);

		seed.At("ab", "c").ShouldNotBe(seed.At("a", "bc"));
	}

	[Fact]
	public void At_ChainsInOrder()
	{
		Seed seed = new(7);
		SeedPart a = "a";
		SeedPart b = 2;
		SeedPart c = 3L;

		seed.At(a, b).ShouldBe(seed.At(a).At(b));
		seed.At(a, b, c).ShouldBe(seed.At(a).At(b).At(c));
		seed.At(a, b).ShouldNotBe(seed.At(b, a));
		seed.At([a, b, c, "d"]).ShouldBe(seed.At(a).At(b).At(c).At("d"));
	}

	[Fact]
	public void At_TextAndNumberDiffer_AndFromBitsIsUsedAsIs()
	{
		Seed seed = new(7);

		seed.At("12").ShouldNotBe(seed.At(12));
		seed.At(12).ShouldBe(seed.At(12L));
		seed.At(SeedPart.FromBits(5)).ShouldBe(seed.At(SeedPart.FromBits(5)));
		seed.At(SeedPart.FromBits(5)).ShouldNotBe(seed.At(SeedPart.FromBits(6)));
	}

	[Fact]
	public void SingleValueMethods_MatchAFreshDice()
	{
		Seed seed = Seed.From("parity");

		seed.Double().ShouldBe(seed.Dice().Double());
		seed.Float().ShouldBe(seed.Dice().Float());
		seed.Range(3, 90).ShouldBe(seed.Dice().Range(3, 90));
		seed.Range(-5L, long.MaxValue).ShouldBe(seed.Dice().Range(-5L, long.MaxValue));
		seed.Range(1.5, 9.5).ShouldBe(seed.Dice().Range(1.5, 9.5));
		seed.Range(1.5f, 9.5f).ShouldBe(seed.Dice().Range(1.5f, 9.5f));
		seed.Chance(0.5).ShouldBe(seed.Dice().Chance(0.5));
		seed.Bell(10.0, 2.0).ShouldBe(seed.Dice().Bell(10.0, 2.0));
		seed.Bell(10f, 2f).ShouldBe(seed.Dice().Bell(10f, 2f));
	}
}
