namespace Auxil.Randomness;

/// <summary>One saved bag of a <see cref="BagSet{TKey, T}" /> and its dice.</summary>
/// <param name="Bag">The saved bag.</param>
/// <param name="Dice">The saved dice of this bag's key.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record BagSetEntry<T>(ShuffleBagState<T> Bag, DiceState Dice);
