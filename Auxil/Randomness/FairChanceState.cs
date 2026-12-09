namespace Auxil.Randomness;

/// <summary>A saved <see cref="FairChance" />. The dice is not included: save your dice too.</summary>
/// <param name="Misses">The misses since the last hit.</param>
[PublicAPI]
public readonly record struct FairChanceState(int Misses);
