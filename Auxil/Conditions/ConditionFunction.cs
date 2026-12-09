namespace Auxil.Conditions;

/// <summary>A function a condition can call, such as <c>knows(rumour)</c>.</summary>
/// <param name="values">The values the condition is checked with, to read any slot by name.</param>
/// <param name="arguments">The arguments written in the condition, one per declared <see cref="ConditionArg" />.</param>
/// <returns>The result of the function. It must not throw.</returns>
[PublicAPI]
public delegate bool ConditionFunction(
	IConditionValues values,
	ReadOnlySpan<ConditionArgument> arguments
);
