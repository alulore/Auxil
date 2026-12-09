namespace Auxil.Randomness;

/// <summary>A saved <see cref="ShuffleBag{T}" />. The dice is not included: save your dice too.</summary>
/// <param name="Items">Every item in the bag.</param>
/// <param name="Remaining">The items still to draw this round, in draw order.</param>
/// <param name="Recent">The most recently drawn items, oldest first.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record ShuffleBagState<T>(T[] Items, T[] Remaining, T[] Recent);
