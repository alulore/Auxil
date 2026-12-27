using System.Text.Json;
using Auxil.Collections;
using Auxil.Randomness;

namespace Auxil.Tests.Collections;

/// <summary>Tests for meters: filling and draining by time, spending, waiting for a value, limits and saving.</summary>
public sealed class MeterTests
{
	[Fact]
	public void Value_FollowsTimeAndStopsAtTheEnds()
	{
		Meter stamina = new(min: 0, max: 100, value: 40, rate: 5, currentTime: 0);

		stamina.ValueAt(4).ShouldBe(60);
		stamina.FractionAt(4).ShouldBe(0.6);
		stamina.ValueAt(50).ShouldBe(100);
		stamina.ValueAt(4).ShouldBe(60);

		stamina.SetRate(-2, 4);

		stamina.ValueAt(10).ShouldBe(48);
		stamina.ValueAt(1000).ShouldBe(0);
		stamina.Rate.ShouldBe(-2);

		stamina.SetRange(10, 20, 10);

		stamina.ValueAt(10).ShouldBe(20);
		stamina.ValueAt(1000).ShouldBe(10);
		stamina.FractionAt(1000).ShouldBe(0);

		Meter still = new(min: 0, max: 100, value: 90, rate: 0, currentTime: 0);
		still.SetRange(0, 50, 1);

		still.ValueAt(1).ShouldBe(50);
	}

	[Fact]
	public void SpendTakeAndAdd_StayInsideTheRange()
	{
		Meter meter = new(min: 10, max: 50, value: 30, rate: 1, currentTime: 0);

		meter.TrySpend(26, 5).ShouldBeFalse();
		meter.ValueAt(5).ShouldBe(35);
		meter.TrySpend(25, 5).ShouldBeTrue();
		meter.ValueAt(5).ShouldBe(10);
		meter.ValueAt(8).ShouldBe(13);

		meter.Take(2, 8).ShouldBe(2);
		meter.Take(40, 8).ShouldBe(1);
		meter.ValueAt(8).ShouldBe(10);

		meter.Add(15, 8).ShouldBe(15);
		meter.Add(100, 8).ShouldBe(25);
		meter.ValueAt(8).ShouldBe(50);
	}

	[Fact]
	public void TimeUntil() =>
		Cases.Each(
			(double rate, double target, double? expected) =>
				new Meter(0, 100, 40, rate, 0).TimeUntil(target, 2).ShouldBe(expected),
			[
				(5, 100, 10),
				(5, 50, 0),
				(5, 45, null),
				(5, 101, null),
				(-5, 0, 6),
				(-5, 40, null),
				(-5, -1, null),
				(0, 40, 0),
				(0, 50, null),
				(1e-320, 100, null),
			]
		);

	[Fact]
	public void TimeUntil_IsAlwaysLongEnoughAndHardlyLonger() =>
		Cases.Each(
			(int seed) =>
			{
				Dice dice = Seed.From("meter").At(seed).Dice();
				double low = dice.Range(0.0, 50.0);
				double high = dice.Range(51.0, 100.0);
				double rate = dice.Range(0.001, 3.0);
				double currentTime = dice.Range(0.0, 1_000_000.0);
				Meter filling = new(0, 100, low, rate, currentTime);
				Meter draining = new(0, 100, high, -rate, currentTime);

				double fillWait = filling.TimeUntil(high, currentTime).ShouldNotBeNull();
				double drainWait = draining.TimeUntil(low, currentTime).ShouldNotBeNull();

				filling.ValueAt(currentTime + fillWait).ShouldBeInRange(high, high + 1e-8);
				draining.ValueAt(currentTime + drainWait).ShouldBeInRange(low - 1e-8, low);
			},
			[.. Enumerable.Range(0, 100)]
		);

	[Fact]
	public void Throws()
	{
		Meter meter = new(0, 100, 40, 5, 0);
		meter.TrySpend(1, 5).ShouldBeTrue();

		Cases.Each(
			(Action call) => Should.Throw<ArgumentOutOfRangeException>(call),
			[
				() => meter.ValueAt(4),
				() => meter.TimeUntil(100, 4),
				() => meter.TrySpend(1, 4),
				() => meter.Take(1, 4),
				() => meter.Add(1, 4),
				() => meter.SetRate(1, 4),
				() => meter.SetRange(0, 1, 4),
				() => meter.ValueAt(double.NaN),
				() => meter.TimeUntil(double.NaN, 5),
				() => meter.TrySpend(-1, 5),
				() => meter.Take(-1, 5),
				() => meter.Add(double.PositiveInfinity, 5),
				() => meter.SetRate(double.NaN, 5),
				() => meter.SetRange(1, 1, 5),
				() => _ = new Meter(0, 100, 101, 5, 0),
				() => _ = new Meter(0, 100, -1, 5, 0),
				() => _ = new Meter(0, 100, 40, 5, double.NaN),
			]
		);

		meter.ToState().ShouldBe(new MeterState(0, 100, 64, 5, 5));
	}

	[Fact]
	public void State()
	{
		Meter meter = new(0, 100, 40, 5, 0);
		meter.TrySpend(30, 4);

		string json = JsonSerializer.Serialize(meter.ToState());
		Meter restored = Meter.FromState(
			JsonSerializer.Deserialize<MeterState>(json).ShouldNotBeNull()
		);

		json.ShouldBe("{\"Min\":0,\"Max\":100,\"Value\":30,\"Rate\":5,\"ChangedAt\":4}");
		restored.ValueAt(6).ShouldBe(40);
		Should.Throw<ArgumentOutOfRangeException>(() => restored.ValueAt(3));
	}
}
