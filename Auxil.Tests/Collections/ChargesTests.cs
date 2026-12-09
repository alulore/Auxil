using System.Text.Json;
using Auxil.Collections;

namespace Auxil.Tests.Collections;

/// <summary>Tests for charges: lazy recharging, keeping progress when using, backwards time and saving.</summary>
public sealed class ChargesTests
{
	[Fact]
	public void ThreeChargesADay_FollowTheTimeline()
	{
		Charges charges = new(3, 1.0, 0.0);

		charges.TryUse(0.0, 3).ShouldBeTrue();

		charges.Available(0.0).ShouldBe(0);
		charges.Available(0.5).ShouldBe(0);
		charges.NextChargeIn(0.5).ShouldBe(0.5);
		charges.Available(1.0).ShouldBe(1);
		charges.Available(2.5).ShouldBe(2);
		charges.Available(10.0).ShouldBe(3);
		charges.NextChargeIn(10.0).ShouldBe(0.0);
	}

	[Fact]
	public void UsingWhileNotFull_KeepsProgressTowardTheNextCharge()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(0.0, 3);

		charges.TryUse(2.5).ShouldBeTrue();

		charges.Available(2.5).ShouldBe(1);
		charges.NextChargeIn(2.5).ShouldBe(0.5);
		charges.Available(3.0).ShouldBe(2);
	}

	[Fact]
	public void UsingFromFull_StartsTheWaitFromThatMoment()
	{
		Charges charges = new(3, 2.0, 0.0);

		charges.TryUse(5.0);

		charges.Available(5.0).ShouldBe(2);
		charges.NextChargeIn(5.0).ShouldBe(2.0);
		charges.Available(7.0).ShouldBe(3);
	}

	[Fact]
	public void UsingAgainBeforeARecharge_DoesNotResetTheClock()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(0.0);
		charges.TryUse(0.4);
		charges.TryUse(0.8);

		charges.NextChargeIn(0.8).ShouldBe(0.2, 1e-12);
		charges.Available(1.0).ShouldBe(1);
	}

	[Fact]
	public void TryUse_WithNoneLeft_ReturnsFalseAndChangesNothing()
	{
		Charges charges = new(2, 1.0, 0.0, start: 0);

		charges.TryUse(0.5).ShouldBeFalse();

		charges.Available(0.5).ShouldBe(0);
		charges.NextChargeIn(0.5).ShouldBe(0.5);
		charges.Available(1.0).ShouldBe(1);
	}

	[Fact]
	public void TryUse_MoreThanAvailable_UsesNothing()
	{
		Charges charges = new(3, 1.0, 0.0, start: 2);

		charges.TryUse(0.0, 3).ShouldBeFalse();

		charges.Available(0.0).ShouldBe(2);
		charges.TryUse(0.0, 2).ShouldBeTrue();
		charges.Available(0.0).ShouldBe(0);
	}

	[Fact]
	public void Start_DefaultsToFullAndCanBeLower()
	{
		new Charges(4, 1.0, 0.0).Available(0.0).ShouldBe(4);
		new Charges(4, 1.0, 0.0, 1).Available(0.0).ShouldBe(1);
		new Charges(4, 1.0, 10.0, 1).Available(12.5).ShouldBe(3);
	}

	[Fact]
	public void Refill_FillsEverythingAndRestartsTheWait()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(0.0, 3);

		charges.Refill(0.4);
		charges.TryUse(0.5);

		charges.Available(0.5).ShouldBe(2);
		charges.NextChargeIn(0.5).ShouldBe(1.0);
	}

	[Theory]
	[InlineData(0.1)]
	[InlineData(0.3)]
	[InlineData(1.0 / 3.0)]
	[InlineData(7.0)]
	public void Recharge_AtEachChargeTime_CountsEveryChargeDespiteRounding(double rechargeTime)
	{
		Charges charges = new(40, rechargeTime, 0.0, start: 0);

		int[] available =
		[
			.. Enumerable
				.Range(1, 40)
				.Select(k => charges.Available(rechargeTime + ((k - 1) * rechargeTime))),
		];

		available.ShouldBe(Enumerable.Range(1, 40));
	}

	[Theory]
	[InlineData(2.0999999999999996, 4)]
	[InlineData(13.999999999999998, 20)]
	public void Recharge_WhenDivisionRoundsTheWrongWay_StillFollowsTheChargeTimes(
		double now,
		int expected
	)
	{
		Charges charges = new(100, 0.7, -0.7, start: 0);

		charges.Available(now).ShouldBe(expected);
	}

	[Fact]
	public void Time_GoingBackPastAnEarlierUse_Throws()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(5.0);

		Should.Throw<ArgumentOutOfRangeException>(() => charges.Available(4.0));
		Should.Throw<ArgumentOutOfRangeException>(() => charges.TryUse(4.0));
		Should.Throw<ArgumentOutOfRangeException>(() => charges.Refill(4.0));
		Should.Throw<ArgumentOutOfRangeException>(() => charges.NextChargeIn(4.0));
	}

	[Fact]
	public void Reading_DoesNotAdvanceTheClock()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(0.0, 3);

		charges.Available(50.0).ShouldBe(3);

		charges.Available(0.5).ShouldBe(0);
	}

	[Fact]
	public void Constructor_WithBadArguments_Throws()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new Charges(0, 1.0, 0.0));
		Should.Throw<ArgumentOutOfRangeException>(() => new Charges(2, 0.0, 0.0));
		Should.Throw<ArgumentOutOfRangeException>(() => new Charges(2, double.NaN, 0.0));
		Should.Throw<ArgumentOutOfRangeException>(() => new Charges(2, 1.0, double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => new Charges(2, 1.0, 0.0, 3));
		Should.Throw<ArgumentOutOfRangeException>(() => new Charges(2, 1.0, 0.0, -1));
	}

	[Fact]
	public void TryUse_WithABadCountOrTime_Throws()
	{
		Charges charges = new(2, 1.0, 0.0);

		Should.Throw<ArgumentOutOfRangeException>(() => charges.TryUse(0.0, 0));
		Should.Throw<ArgumentOutOfRangeException>(() => charges.TryUse(0.0, 3));
		Should.Throw<ArgumentOutOfRangeException>(() => charges.TryUse(double.NaN));
	}

	[Fact]
	public void State_RestoresAndContinuesIdentically()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(0.0, 3);
		charges.TryUse(2.5);

		Charges restored = Charges.FromState(charges.ToState());

		restored.Available(2.5).ShouldBe(1);
		restored.NextChargeIn(2.5).ShouldBe(0.5);
		restored.Available(3.0).ShouldBe(2);
		restored.Max.ShouldBe(3);
		restored.RechargeTime.ShouldBe(1.0);
	}

	[Fact]
	public void State_SurvivesAJsonRoundTrip()
	{
		Charges charges = new(3, 1.0, 0.0);
		charges.TryUse(0.0, 2);

		string json = JsonSerializer.Serialize(charges.ToState());
		ChargesState? state = JsonSerializer.Deserialize<ChargesState>(json);
		Charges restored = Charges.FromState(state.ShouldNotBeNull());

		json.ShouldBe(
			"{\"Max\":3,\"RechargeTime\":1,\"Count\":1,\"NextChargeAt\":1,\"SyncedAt\":0}"
		);
		restored.Available(1.0).ShouldBe(2);
	}

	[Fact]
	public void FromState_WithBadValues_Throws()
	{
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Charges.FromState(new ChargesState(3, 1.0, 5, 1.0, 0.0))
		);
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Charges.FromState(new ChargesState(3, 1.0, 1, double.NaN, 0.0))
		);
	}
}
