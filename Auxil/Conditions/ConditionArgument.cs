namespace Auxil.Conditions;

/// <summary>
/// One argument value a <see cref="ConditionFunction" /> receives. Read the property that fits the declared
/// <see cref="ConditionArg" />: <see cref="Flag" /> for a flag, <see cref="Number" /> for a number and
/// <see cref="Text" /> for text and one-of arguments.
/// </summary>
/// <param name="Text">The text, for text and one-of arguments.</param>
/// <param name="Number">The number, for number arguments.</param>
/// <param name="Flag">The flag, for flag arguments.</param>
[PublicAPI]
public readonly record struct ConditionArgument(string Text, double Number, bool Flag);
