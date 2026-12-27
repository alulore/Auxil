using System.Diagnostics.CodeAnalysis;
using Auxil.Conditions;

namespace Auxil.Formulas;

/// <summary>
/// The names a formula may use: numbers, and functions of your own next to the built-in ones. Build it once with the
/// fluent methods, then share it between formulas and values.
/// </summary>
/// <example>
/// <code>
/// FormulaSchema schema = new FormulaSchema().Number("level", min: 1).Number("strength");
/// </code>
/// </example>
[PublicAPI]
public sealed class FormulaSchema
{
	private readonly Dictionary<string, FormulaFunctionInfo> _functions = new(
		FormulaBuiltIns.All,
		StringComparer.Ordinal
	);

	internal ConditionSchema Slots { get; } = new();

	internal IEnumerable<string> FunctionNames => _functions.Keys;

	/// <summary>Declares a number a formula may read, optionally limited to a range.</summary>
	/// <param name="name">The name: letters, digits and underscores, not starting with a digit, and not a function name.</param>
	/// <param name="min">The smallest value, or null for no limit.</param>
	/// <param name="max">The largest value, or null for no limit.</param>
	public FormulaSchema Number(string name, double? min = null, double? max = null)
	{
		ArgumentNullException.ThrowIfNull(name);

		RequireNotAFunction(name);
		Slots.Number(name, min, max);

		return this;
	}

	/// <summary>Declares a function of your own. It runs each time the formula is worked out.</summary>
	/// <param name="name">The name. It cannot be a number, a reserved word or another function, built-in ones included.</param>
	/// <param name="argumentCount">How many arguments it takes, at least 1.</param>
	/// <param name="function">What it does with them.</param>
	public FormulaSchema Function(string name, int argumentCount, FormulaFunction function)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentOutOfRangeException.ThrowIfLessThan(argumentCount, 1);
		ArgumentNullException.ThrowIfNull(function);

		RequireNotAFunction(name);
		Slots.CheckName(name);
		_functions[name] = new FormulaFunctionInfo(name, argumentCount, argumentCount, function);

		return this;
	}

	internal bool TryGetFunction(
		string name,
		[MaybeNullWhen(false)] out FormulaFunctionInfo function
	) => _functions.TryGetValue(name, out function);

	private void RequireNotAFunction(string name)
	{
		if (_functions.ContainsKey(name))
		{
			throw new ArgumentException($"The name {name} is already a function.", nameof(name));
		}
	}
}
