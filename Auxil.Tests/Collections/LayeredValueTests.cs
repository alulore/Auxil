using System.Text.Json;
using Auxil.Collections;
using Auxil.Randomness;

namespace Auxil.Tests.Collections;

/// <summary>Tests for layered values: amounts and percentages, ending by time, replacing, explaining and saving.</summary>
public sealed class LayeredValueTests
{
	private const double LAYERS_END = 30;

	[Fact]
	public void Value_CountsEachLayerUntilItEnds()
	{
		LayeredValue<string> speed = Speed();

		Cases.Each(
			(double currentTime, double value, double? next, string explained) =>
			{
				speed.ValueAt(currentTime).ShouldBe(value);
				speed.NextChangeAfter(currentTime).ShouldBe(next);
				speed.Explain(currentTime).ShouldBe(explained);
			},
			[
				(5, 21, 8, "10, boots +3, blessing +1, rage +50%"),
				(8, 14, 20, "10, boots +3, blessing +1"),
				(20, 13, null, "10, boots +3"),
			]
		);

		speed.RemoveExpired(8);

		speed.Count.ShouldBe(2);
		speed.ValueAt(8).ShouldBe(14);
		speed.LayersAt(8).Select(layer => layer.Key).ShouldBe(["boots", "blessing"]);
	}

	[Fact]
	public void SameKey_ReplacesItsLayer()
	{
		LayeredValue<string> speed = new(10, StringComparer.OrdinalIgnoreCase);
		speed.Add("blessing", 1, endsAt: 5);
		speed.Add("Blessing", 2, endsAt: 9);

		speed.ValueAt(6).ShouldBe(12);

		speed.AddPercent("blessing", -25);

		speed.Count.ShouldBe(1);
		speed.ValueAt(6).ShouldBe(7.5);
		speed.Explain(6).ShouldBe("10, blessing -25%");
		speed.Remove("BLESSING").ShouldBeTrue();
		speed.Remove("blessing").ShouldBeFalse();
		speed.ValueAt(6).ShouldBe(10);
	}

	[Fact]
	public void Percentages() =>
		Cases.Each(
			(double[] percents, double expected) =>
				Build(50, percents.Select((percent, key) => (key, percent, true)))
					.ValueAt(0)
					.ShouldBe(expected),
			[([15], 57.5), ([10, 10], 60), ([50, -50], 50), ([-80, -80], 0), ([], 50)]
		);

	[Fact]
	public void Order_MakesNoDifferenceAndEndingAllGivesTheBaseBack() =>
		Cases.Each(
			(int seed) =>
			{
				Dice dice = Seed.From("layers").At(seed).Dice();
				double start = dice.Range(-100.0, 100.0);
				(int Key, double Amount, bool IsPercent)[] layers =
				[
					.. Enumerable
						.Range(0, 6)
						.Select(key => (key, dice.Range(-10.0, 10.0), dice.Chance(0.5))),
				];
				LayeredValue<int> forwards = Build(start, layers);
				LayeredValue<int> backwards = Build(start, layers.Reverse());

				forwards.ValueAt(0).ShouldBe(backwards.ValueAt(0));
				forwards.ValueAt(LAYERS_END).ShouldBe(start);
			},
			[.. Enumerable.Range(0, 100)]
		);

	[Fact]
	public void Throws()
	{
		LayeredValue<string> speed = Speed();

		Cases.Each(
			(Action call) => Should.Throw<ArgumentOutOfRangeException>(call),
			[
				() => _ = new LayeredValue<string>(double.NaN),
				() => speed.Base = double.PositiveInfinity,
				() => speed.Add("boots", double.NaN),
				() => speed.AddPercent("boots", 1, double.NaN),
				() => speed.ValueAt(double.NaN),
				() => speed.NextChangeAfter(double.NaN),
				() => speed.LayersAt(double.NaN),
				() => speed.RemoveExpired(double.NaN),
			]
		);

		speed.ValueAt(5).ShouldBe(21);
	}

	[Fact]
	public void State()
	{
		string json = JsonSerializer.Serialize(Speed().ToState());
		LayeredValue<string> restored = LayeredValue<string>.FromState(
			JsonSerializer.Deserialize<LayeredValueState<string>>(json).ShouldNotBeNull()
		);

		restored.Explain(5).ShouldBe("10, boots +3, blessing +1, rage +50%");
		restored.ValueAt(8).ShouldBe(14);

		restored.Base = 20;
		restored.Clear();

		restored.ValueAt(5).ShouldBe(20);
	}

	private static LayeredValue<string> Speed()
	{
		LayeredValue<string> speed = new(10);
		speed.Add("boots", 3);
		speed.Add("blessing", 1, endsAt: 20);
		speed.AddPercent("rage", 50, endsAt: 8);

		return speed;
	}

	private static LayeredValue<int> Build(
		double start,
		IEnumerable<(int Key, double Amount, bool IsPercent)> layers
	)
	{
		LayeredValue<int> value = new(start);

		foreach ((int key, double amount, bool isPercent) in layers)
		{
			if (isPercent)
			{
				value.AddPercent(key, amount, LAYERS_END);
			}
			else
			{
				value.Add(key, amount, LAYERS_END);
			}
		}

		return value;
	}
}
