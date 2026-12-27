using Auxil.Common;

namespace Auxil.Tests.Common;

/// <summary>Tests for changes that all happen or none do.</summary>
public sealed class ChangesTests
{
	private int _gold = 100;

	[Fact]
	public void WithoutKeep_TakesBackTheNewestFirst()
	{
		List<string> log = [];

		using (Changes trade = new())
		{
			trade.Remember(_gold, old => _gold = old);
			_gold -= 50;
			trade.Remember(_gold, old => _gold = old);
			_gold -= 20;
			trade.Do(() => log.Add("sword out"), undo: () => log.Add($"sword back at {_gold}"));
			trade.Do(() => log.Add("shield out"), undo: () => log.Add("shield back"));
		}

		_gold.ShouldBe(100);
		log.ShouldBe(["sword out", "shield out", "shield back", "sword back at 30"]);
	}

	[Fact]
	public void Keep()
	{
		using Changes trade = new();
		trade.Remember(_gold, old => _gold = old);
		_gold -= 50;
		trade.Keep();
		trade.Dispose();

		_gold.ShouldBe(50);
		Cases.Each(
			(Action call) => Should.Throw<InvalidOperationException>(call),
			[
				trade.Keep,
				() => trade.Remember(_gold, old => _gold = old),
				() => trade.Do(() => _gold = 0, undo: () => _gold = 1),
			]
		);
		_gold.ShouldBe(50);
	}

	[Fact]
	public void ChangeThatThrows_TakesBackOnlyTheOnesBeforeIt()
	{
		Should.Throw<FormatException>(() =>
		{
			using Changes trade = new();
			trade.Do(() => _gold -= 50, undo: () => _gold += 50);
			trade.Do(() => throw new FormatException(), undo: () => _gold += 1_000);
		});

		_gold.ShouldBe(100);
	}

	[Fact]
	public void UndoThatThrows_DoesNotStopTheOthers()
	{
		Changes trade = new();
		trade.Do(() => _gold -= 50, undo: () => _gold += 50);
		trade.Remember("sword", _ => throw new FormatException());
		trade.Do(() => _gold -= 7, undo: () => _gold += 7);

		Should.Throw<FormatException>(trade.Dispose);
		_gold.ShouldBe(100);
	}
}
