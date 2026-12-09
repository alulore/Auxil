namespace Auxil.Randomness;

/// <summary>A saved <see cref="DrawPile{T}" />. The dice is not included: save your dice too.</summary>
/// <param name="DrawPile">The draw pile, top first.</param>
/// <param name="Discards">The discard pile, top last.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record DrawPileState<T>(T[] DrawPile, T[] Discards);
