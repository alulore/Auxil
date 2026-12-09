namespace Auxil.Randomness;

/// <summary>
/// A chance that rises after every miss and resets after a hit, so long losing streaks cannot
/// happen while the long-run hit rate still equals the requested chance (a pseudo-random
/// distribution). On attempt n since the last hit the chance is <c>min(1, C * n)</c>, where C is
/// found once, with plain arithmetic only, so it is the same on every platform. The class does
/// not own the dice and does not save it: save your dice too.
/// </summary>
[PublicAPI]
public sealed class FairChance
{
	/// <summary>The smallest chance allowed. For rarer events use <see cref="Dice.Chance" />.</summary>
	public const double MIN_CHANCE = 0.001;

	private const int BISECTION_STEPS = 64;

	private readonly Dice _dice;
	private readonly double _increment;

	/// <summary>Creates a fair chance.</summary>
	/// <param name="chance">The long-run hit rate, from <see cref="MIN_CHANCE" /> up to 1.</param>
	/// <param name="dice">The dice to roll with. The object does not own it.</param>
	public FairChance(double chance, Dice dice)
	{
		if (double.IsNaN(chance) || chance < MIN_CHANCE || chance > 1)
		{
			throw new ArgumentOutOfRangeException(
				nameof(chance),
				chance,
				"The chance must be from MIN_CHANCE to 1. For rarer events use Dice.Chance."
			);
		}

		ArgumentNullException.ThrowIfNull(dice);

		Chance = chance;
		_dice = dice;
		_increment = chance >= 1 ? 1 : FindIncrement(chance);
		MaxMisses = AttemptsForCertainHit(_increment) - 1;
	}

	/// <summary>The requested long-run hit rate.</summary>
	public double Chance { get; }

	/// <summary>The misses since the last hit.</summary>
	public int Misses { get; private set; }

	/// <summary>The longest possible losing streak.</summary>
	public int MaxMisses { get; }

	/// <summary>The chance the next roll hits.</summary>
	public double CurrentChance => Math.Min(1, _increment * (Misses + 1));

	/// <summary>Rolls once. A hit resets the misses and a miss raises the next chance.</summary>
	public bool Roll()
	{
		bool hit = _dice.Double() < CurrentChance;
		Misses = hit ? 0 : Misses + 1;

		return hit;
	}

	/// <summary>Forgets the misses.</summary>
	public void Reset() => Misses = 0;

	/// <summary>Captures the misses. Save the dice separately.</summary>
	public FairChanceState Save() => new(Misses);

	/// <summary>Restores the misses from a saved state.</summary>
	/// <param name="state">The state from <see cref="Save" />.</param>
	public void Restore(FairChanceState state)
	{
		if (state.Misses < 0 || state.Misses > MaxMisses)
		{
			throw new ArgumentOutOfRangeException(
				nameof(state),
				state,
				"The misses must be between 0 and MaxMisses."
			);
		}

		Misses = state.Misses;
	}

	private static int AttemptsForCertainHit(double increment) => (int)Math.Ceiling(1 / increment);

	private static double LongRunRate(double increment)
	{
		int attempts = AttemptsForCertainHit(increment);
		double survive = 1;
		double expectedAttempts = 0;

		for (int n = 1; n <= attempts; n++)
		{
			double hitChance = Math.Min(1, increment * n);
			expectedAttempts += n * survive * hitChance;
			survive *= 1 - hitChance;
		}

		return 1 / expectedAttempts;
	}

	private static double FindIncrement(double chance)
	{
		double low = 0;
		double high = chance;

		for (int i = 0; i < BISECTION_STEPS; i++)
		{
			double middle = (low + high) / 2;

			if (LongRunRate(middle) < chance)
			{
				low = middle;
			}
			else
			{
				high = middle;
			}
		}

		return high;
	}
}
