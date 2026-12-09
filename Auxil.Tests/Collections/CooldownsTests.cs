using System.Text.Json;
using Auxil.Collections;

namespace Auxil.Tests.Collections;

/// <summary>Tests for cooldowns: starting, readiness, remaining time, clearing, expiry and saving.</summary>
public sealed class CooldownsTests
{
	[Fact]
	public void Key_NeverStarted_IsReady()
	{
		Cooldowns<string> cooldowns = new();

		cooldowns.IsReady("story", 5.0).ShouldBeTrue();
		cooldowns.Remaining("story", 5.0).ShouldBe(0.0);
	}

	[Fact]
	public void Start_BlocksUntilTheEndTime_AndIsReadyExactlyThen()
	{
		Cooldowns<string> cooldowns = new();

		cooldowns.Start("story", 10.0, 3.0);

		cooldowns.IsReady("story", 10.0).ShouldBeFalse();
		cooldowns.IsReady("story", 12.9).ShouldBeFalse();
		cooldowns.IsReady("story", 13.0).ShouldBeTrue();
		cooldowns.IsReady("story", 20.0).ShouldBeTrue();
	}

	[Fact]
	public void Remaining_CountsDownToZero()
	{
		Cooldowns<string> cooldowns = new();
		cooldowns.Start("story", 10.0, 3.0);

		cooldowns.Remaining("story", 10.0).ShouldBe(3.0);
		cooldowns.Remaining("story", 11.5).ShouldBe(1.5);
		cooldowns.Remaining("story", 13.0).ShouldBe(0.0);
		cooldowns.Remaining("story", 99.0).ShouldBe(0.0);
	}

	[Fact]
	public void Start_AgainReplacesTheCooldown_EvenWithAShorterOne()
	{
		Cooldowns<string> cooldowns = new();
		cooldowns.Start("story", 0.0, 10.0);

		cooldowns.Start("story", 2.0, 1.0);

		cooldowns.Remaining("story", 2.0).ShouldBe(1.0);
		cooldowns.IsReady("story", 3.0).ShouldBeTrue();
	}

	[Fact]
	public void Start_WithZeroDuration_IsReadyAtOnce()
	{
		Cooldowns<string> cooldowns = new();

		cooldowns.Start("story", 4.0, 0.0);

		cooldowns.IsReady("story", 4.0).ShouldBeTrue();
	}

	[Fact]
	public void Keys_AreIndependent()
	{
		Cooldowns<string> cooldowns = new();

		cooldowns.Start("story", 0.0, 5.0);

		cooldowns.IsReady("joke", 1.0).ShouldBeTrue();
		cooldowns.IsReady("story", 1.0).ShouldBeFalse();
	}

	[Fact]
	public void Clear_ReadiesOnlyThatKey()
	{
		Cooldowns<string> cooldowns = new();
		cooldowns.Start("a", 0.0, 5.0);
		cooldowns.Start("b", 0.0, 5.0);

		cooldowns.Clear("a");

		cooldowns.IsReady("a", 1.0).ShouldBeTrue();
		cooldowns.IsReady("b", 1.0).ShouldBeFalse();
	}

	[Fact]
	public void ClearAll_ReadiesEverything()
	{
		Cooldowns<string> cooldowns = new();
		cooldowns.Start("a", 0.0, 5.0);
		cooldowns.Start("b", 0.0, 5.0);

		cooldowns.ClearAll();

		cooldowns.ToState().EndTimes.ShouldBeEmpty();
	}

	[Fact]
	public void RemoveExpired_DropsOnlyEndedCooldowns()
	{
		Cooldowns<string> cooldowns = new();
		cooldowns.Start("ended", 0.0, 2.0);
		cooldowns.Start("exact", 0.0, 3.0);
		cooldowns.Start("active", 0.0, 9.0);

		cooldowns.RemoveExpired(3.0);

		cooldowns.ToState().EndTimes.Keys.ShouldBe(["active"]);
		cooldowns.Remaining("active", 3.0).ShouldBe(6.0);
	}

	[Fact]
	public void Comparer_DecidesWhenKeysAreTheSame()
	{
		Cooldowns<string> cooldowns = new(StringComparer.OrdinalIgnoreCase);

		cooldowns.Start("Story", 0.0, 5.0);

		cooldowns.IsReady("STORY", 1.0).ShouldBeFalse();
	}

	[Fact]
	public void Start_WithABadNowOrDuration_Throws()
	{
		Cooldowns<string> cooldowns = new();

		Should.Throw<ArgumentOutOfRangeException>(() => cooldowns.Start("a", double.NaN, 1.0));
		Should.Throw<ArgumentOutOfRangeException>(() =>
			cooldowns.Start("a", double.PositiveInfinity, 1.0)
		);
		Should.Throw<ArgumentOutOfRangeException>(() => cooldowns.Start("a", 0.0, -1.0));
		Should.Throw<ArgumentOutOfRangeException>(() =>
			cooldowns.Start("a", 0.0, double.PositiveInfinity)
		);
	}

	[Fact]
	public void QueriesWithABadNow_Throw()
	{
		Cooldowns<string> cooldowns = new();

		Should.Throw<ArgumentOutOfRangeException>(() => cooldowns.IsReady("a", double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => cooldowns.Remaining("a", double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => cooldowns.RemoveExpired(double.NaN));
	}

	[Fact]
	public void State_SurvivesAJsonRoundTrip()
	{
		Cooldowns<string> cooldowns = new();
		cooldowns.Start("story", 10.0, 3.5);
		cooldowns.Start("joke", 11.0, 1.0);

		string json = JsonSerializer.Serialize(cooldowns.ToState());
		CooldownsState<string>? state = JsonSerializer.Deserialize<CooldownsState<string>>(json);
		Cooldowns<string> restored = Cooldowns<string>.FromState(state.ShouldNotBeNull());

		json.ShouldBe("{\"EndTimes\":{\"story\":13.5,\"joke\":12}}");
		restored.Remaining("story", 12.0).ShouldBe(1.5);
		restored.IsReady("joke", 12.0).ShouldBeTrue();
	}

	[Fact]
	public void FromState_WithAnEndTimeThatIsNotFinite_Throws() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Cooldowns<string>.FromState(
				new CooldownsState<string>(new Dictionary<string, double> { ["a"] = double.NaN })
			)
		);
}
