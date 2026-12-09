using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for the draw pile: counts, positions, reshuffling, card moves and saving.</summary>
public sealed class DrawPileTests
{
	[Fact]
	public void Draw_ReturnsExactlyTheAddedCopies()
	{
		DrawPile<string> pile = new(new Seed(1).Dice()) { { "gold", 3 }, { "gem", 1 } };

		string[] drawn = [.. pile.Draw(4)];

		drawn.Order(StringComparer.Ordinal).ShouldBe(["gem", "gold", "gold", "gold"]);
		pile.DrawCount.ShouldBe(0);
	}

	[Fact]
	public void Add_PlacesTheGemUniformlyInThePile()
	{
		int[] positions =
		[
			.. Enumerable
				.Range(0, 4000)
				.Select(seed =>
					new DrawPile<string>(new Seed((ulong)seed).Dice())
					{
						{ "gold", 3 },
						{ "gem", 1 },
					}
						.ToList()
						.IndexOf("gem")
				),
		];

		Enumerable
			.Range(0, 4)
			.ShouldAllBe(position =>
				Math.Abs((positions.Count(p => p == position) / 4000.0) - 0.25) < 0.03
			);
	}

	[Fact]
	public void Add_WithNegativeCount_Throws()
	{
		DrawPile<int> pile = new(new Seed(1).Dice());

		Should.Throw<ArgumentOutOfRangeException>(() => pile.Add(1, -1));
	}

	[Fact]
	public void Draw_WhenEmpty_ThrowsAndTryDrawReturnsFalse()
	{
		DrawPile<int> pile = new(new Seed(1).Dice());

		Should.Throw<InvalidOperationException>(() => pile.Draw());
		pile.TryDraw(out int item).ShouldBeFalse();
		item.ShouldBe(0);
	}

	[Fact]
	public void Draw_AutoReshufflesTheDiscardsWhenTheDrawPileIsEmpty()
	{
		DrawPile<int> pile = new(new Seed(2).Dice())
		{
			{ 1 },
			{ 2 },
			{ 3 },
		};
		int[] first = [.. pile.Draw(3)];
		first.ToList().ForEach(pile.Discard);

		pile.DiscardCount.ShouldBe(3);
		int[] again = [.. pile.Draw(3)];

		again.Order().ShouldBe([1, 2, 3]);
		pile.DiscardCount.ShouldBe(0);
	}

	[Fact]
	public void Draw_WithoutAutoReshuffle_DoesNotTouchTheDiscards()
	{
		DrawPile<int> pile = new(new Seed(2).Dice(), autoReshuffle: false);
		pile.Discard(5);

		Should.Throw<InvalidOperationException>(() => pile.Draw());
		pile.DiscardCount.ShouldBe(1);
		pile.Discards.ShouldBe([5]);
	}

	[Fact]
	public void PutOnTopAndBottom_KeepTheOrder()
	{
		DrawPile<string> pile = new(new Seed(3).Dice());
		pile.PutOnBottom("b");
		pile.PutOnBottom("c");
		pile.PutOnTop("a");

		pile.ShouldBe(["a", "b", "c"]);
		pile.Peek().ShouldBe("a");
		pile.Peek(2).ShouldBe(["a", "b"]);
		pile.DrawCount.ShouldBe(3);
	}

	[Fact]
	public void Peek_WhenEmpty_Throws()
	{
		DrawPile<int> pile = new(new Seed(3).Dice());

		Should.Throw<InvalidOperationException>(() => pile.Peek());
		pile.Peek(3).ShouldBeEmpty();
	}

	[Fact]
	public void Draw_PastTheEnd_ReturnsFewerCards()
	{
		DrawPile<int> pile = new(new Seed(4).Dice()) { { 7, 2 } };

		pile.Draw(5).ShouldBe([7, 7]);
	}

	[Fact]
	public void Discards_ListsTheMostRecentLast()
	{
		DrawPile<int> pile = new(new Seed(4).Dice());
		pile.Discard(1);
		pile.Discard(2);

		pile.Discards.ShouldBe([1, 2]);
	}

	[Fact]
	public void ShuffleInAndShuffle_KeepEveryCard()
	{
		DrawPile<int> pile = new(new Seed(5).Dice());
		pile.PutOnBottom(1);
		pile.PutOnBottom(2);
		pile.ShuffleIn(3);
		pile.Shuffle();

		pile.Order().ShouldBe([1, 2, 3]);
	}

	[Fact]
	public void ReshuffleDiscards_MovesThemIntoTheDrawPile()
	{
		DrawPile<int> pile = new(new Seed(6).Dice()) { 1 };
		pile.Discard(2);
		pile.Discard(3);

		pile.ReshuffleDiscards();

		pile.Order().ShouldBe([1, 2, 3]);
		pile.DiscardCount.ShouldBe(0);
	}

	[Fact]
	public void SaveAndLoad_ContinueIdentically()
	{
		Dice dice = new Seed(7).Dice();
		DrawPile<int> pile = new(dice)
		{
			{ 1, 3 },
			{ 2, 3 },
			{ 3, 3 },
		};
		pile.Draw(4).ToList().ForEach(pile.Discard);

		DrawPileState<int> state = pile.Save();
		DiceState diceState = dice.Save();
		int[] expected = [.. pile.Draw(20)];
		DrawPile<int> restored = DrawPile<int>.Load(state, Dice.Load(diceState));

		restored.Draw(20).ShouldBe(expected);
	}
}
