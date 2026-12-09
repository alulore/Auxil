namespace Auxil.Randomness;

/// <summary>A saved <see cref="Dice" />: its seed value and how many draws it has made.</summary>
/// <param name="Seed">The seed value of the dice.</param>
/// <param name="Position">The number of draws already made.</param>
[PublicAPI]
public readonly record struct DiceState(ulong Seed, ulong Position);
