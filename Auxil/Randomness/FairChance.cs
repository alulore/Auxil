using System.Collections.Concurrent;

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
	public const double MIN_CHANCE = 1e-6;

	private const double CLOSED_FORM_BELOW = 1e-4;
	private const int BRACKET_STEPS = 64;
	private const int ROOT_STEPS = 40;
	private const double ROOT_PRECISION = 1e-13;
	private const double NEGLIGIBLE_SURVIVAL = 1e-18;

	private static readonly ConcurrentDictionary<double, double> Increments = new();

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
		_increment = chance >= 1 ? 1 : Increments.GetOrAdd(chance, FindIncrement);
		MaxMisses = AttemptsForCertainHit(_increment) - 1;
	}

	/// <summary>The requested long-run hit rate.</summary>
	public double Chance { get; }

	/// <summary>The misses since the last hit.</summary>
	public int Misses { get; private set; }

	/// <summary>The longest possible losing streak.</summary>
	public long MaxMisses { get; }

	/// <summary>The chance the next roll hits.</summary>
	public double CurrentChance => Math.Min(1, _increment * (Misses + 1));

	/// <summary>Rolls once. A hit resets the misses and a miss raises the next chance.</summary>
	public bool Roll()
	{
		bool hit = _dice.Double() < CurrentChance;
		Misses = hit ? 0 : (Misses == int.MaxValue ? Misses : Misses + 1);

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

	private static long AttemptsForCertainHit(double increment) =>
		(long)Math.Ceiling(1 / increment);

	private static double LongRunRate(double increment)
	{
		long attempts = AttemptsForCertainHit(increment);
		double survive = 1;
		double expectedAttempts = 0;

		for (long n = 1; n <= attempts && survive >= NEGLIGIBLE_SURVIVAL; n++)
		{
			double hitChance = Math.Min(1, increment * n);
			expectedAttempts += n * survive * hitChance;
			survive *= 1 - hitChance;
		}

		return 1 / expectedAttempts;
	}

	private static double FindIncrement(double chance)
	{
		if (chance < CLOSED_FORM_BELOW)
		{
			return AsymptoticIncrement(chance);
		}

		double guess = Math.Min(chance, Math.PI * chance * chance / 2);
		double low = guess;
		double high = guess;
		double lowError = LongRunRate(guess) - chance;
		double highError = lowError;

		if (lowError < 0)
		{
			for (int i = 0; i < BRACKET_STEPS && highError < 0 && high < chance; i++)
			{
				low = high;
				lowError = highError;
				high = Math.Min(high * 2, chance);
				highError = LongRunRate(high) - chance;
			}
		}
		else
		{
			for (int i = 0; i < BRACKET_STEPS && lowError >= 0; i++)
			{
				high = low;
				highError = lowError;
				low /= 2;
				lowError = LongRunRate(low) - chance;
			}
		}

		return Illinois(chance, low, lowError, high, highError);
	}

	/// <summary>From E[n] = sqrt(pi / (2C)) - 1/3 and p = 1 / E[n], accurate to about 1e-8 below the switch point.</summary>
	private static double AsymptoticIncrement(double chance)
	{
		double scaled = chance / (1 + (chance / 3));

		return Math.PI / 2 * scaled * scaled;
	}

	private static double Illinois(
		double chance,
		double low,
		double lowError,
		double high,
		double highError
	)
	{
		double best = high;
		int lastSide = 0;

		for (int i = 0; i < ROOT_STEPS && high - low > high * ROOT_PRECISION; i++)
		{
			best = ((low * highError) - (high * lowError)) / (highError - lowError);
			double error = LongRunRate(best) - chance;

			if (error == 0)
			{
				break;
			}

			if (error > 0)
			{
				high = best;
				highError = error;
				lowError = lastSide == 1 ? lowError / 2 : lowError;
				lastSide = 1;
			}
			else
			{
				low = best;
				lowError = error;
				highError = lastSide == -1 ? highError / 2 : highError;
				lastSide = -1;
			}
		}

		return best;
	}
}
