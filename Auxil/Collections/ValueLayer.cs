namespace Auxil.Collections;

/// <summary>One named change on a <see cref="LayeredValue{TKey}" />.</summary>
/// <param name="Key">What the change comes from.</param>
/// <param name="Amount">How much it changes: a plain amount, or a percentage when <paramref name="IsPercent" /> is true.</param>
/// <param name="IsPercent">Whether <paramref name="Amount" /> is a percentage, where 50 means half as much again.</param>
/// <param name="EndsAt">The moment it stops counting, on the same clock as your <c>currentTime</c>, or null when it stays until removed.</param>
/// <typeparam name="TKey">The key type.</typeparam>
[PublicAPI]
public sealed record ValueLayer<TKey>(TKey Key, double Amount, bool IsPercent, double? EndsAt)
	where TKey : notnull;
