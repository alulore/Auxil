using System.Diagnostics.CodeAnalysis;
using Auxil.Common.Text;

namespace Auxil.Conditions;

/// <summary>
/// The names a condition may use: flag, number, text and one-of slots, and functions. Build it once with the
/// fluent methods, then share it between conditions and values. A template schema holds one of these for its
/// <c>{if}</c> conditions.
/// </summary>
[PublicAPI]
public sealed class ConditionSchema
{
	private readonly Dictionary<string, ConditionSlot> _slots = [];
	private readonly List<ConditionSlot> _slotList = [];
	private readonly Dictionary<string, ConditionFunctionInfo> _functions = [];

	internal IReadOnlyList<ConditionSlot> SlotList => _slotList;

	internal IEnumerable<string> FunctionNames => _functions.Keys;

	/// <summary>Declares a true or false slot.</summary>
	/// <param name="name">The slot name.</param>
	public ConditionSchema Flag(string name) =>
		Declare(name, ConditionKind.Flag, null, null, [], "");

	/// <summary>Declares a number slot, optionally limited to a range.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="min">The smallest value, or null for no limit.</param>
	/// <param name="max">The largest value, or null for no limit.</param>
	public ConditionSchema Number(string name, double? min = null, double? max = null)
	{
		CheckLimit(name, min);
		CheckLimit(name, max);

		if (min > max)
		{
			throw new ArgumentException(
				$"{name}: the minimum {min} is above the maximum {max}.",
				nameof(min)
			);
		}

		return Declare(name, ConditionKind.Number, min, max, [], "");
	}

	/// <summary>Declares a text slot. It can only be compared with == and != and used in <c>in</c>.</summary>
	/// <param name="name">The slot name.</param>
	public ConditionSchema Text(string name) =>
		Declare(name, ConditionKind.Text, null, null, [], "");

	/// <summary>Declares a slot that holds one of a fixed set of values.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="values">The allowed values. At least one, no duplicates.</param>
	public ConditionSchema OneOf(string name, params string[] values)
	{
		ArgumentNullException.ThrowIfNull(values);

		if (values.Length == 0)
		{
			throw new ArgumentException(
				$"{name}: a one-of slot needs at least one value.",
				nameof(values)
			);
		}

		if (
			values.Any(value => value is null)
			|| values.Distinct(StringComparer.Ordinal).Count() != values.Length
		)
		{
			throw new ArgumentException(
				$"{name}: the values must be set and different.",
				nameof(values)
			);
		}

		return Declare(name, ConditionKind.OneOf, null, null, [.. values], "");
	}

	/// <summary>
	/// Declares a function a condition can call: <c>knows(rumour)</c>. It is checked when the condition is parsed
	/// (unknown name, wrong argument count or kind) and runs when the condition is checked.
	/// </summary>
	/// <param name="name">The function name. It cannot be a slot name or a reserved word.</param>
	/// <param name="function">What the function does. It receives the values, so it can read any slot by name.</param>
	/// <param name="arguments">The kind of each argument, in order.</param>
	public ConditionSchema Function(
		string name,
		ConditionFunction function,
		params ConditionArg[] arguments
	)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(function);
		ArgumentNullException.ThrowIfNull(arguments);

		CheckName(name);
		_functions[name] = new ConditionFunctionInfo(name, [.. arguments], function);

		return this;
	}

	internal ConditionSchema Declare(
		string name,
		ConditionKind kind,
		double? min,
		double? max,
		string[] values,
		string description
	)
	{
		Add(name, kind, min, max, values, description);

		return this;
	}

	internal ConditionSlot Add(
		string name,
		ConditionKind kind,
		double? min,
		double? max,
		string[] values,
		string description
	)
	{
		CheckName(name);
		ConditionSlot slot = new(_slotList.Count, name, kind, min, max, values, description);
		_slots[name] = slot;
		_slotList.Add(slot);

		return slot;
	}

	internal bool TryGetSlot(string name, [MaybeNullWhen(false)] out ConditionSlot slot) =>
		_slots.TryGetValue(name, out slot);

	internal bool TryGetFunction(
		string name,
		[MaybeNullWhen(false)] out ConditionFunctionInfo function
	) => _functions.TryGetValue(name, out function);

	internal ConditionSlot Find(string name)
	{
		if (_slots.TryGetValue(name, out ConditionSlot? slot))
		{
			return slot;
		}

		string? close = Suggest.Closest(name, _slotList.Select(item => item.Name));

		throw new ArgumentException(
			close is null
				? $"The schema has no slot {name}."
				: $"The schema has no slot {name}. Did you mean {close}?",
			nameof(name)
		);
	}

	internal ConditionSlot Require(string name, ConditionKind kind, string expected)
	{
		ConditionSlot slot = Find(name);

		return slot.Kind == kind || (kind == ConditionKind.Text && slot.Kind == ConditionKind.OneOf)
			? slot
			: throw new ArgumentException(
				$"{name} is {slot.Describe()}, not {expected}.",
				nameof(name)
			);
	}

	private static void CheckLimit(string name, double? limit)
	{
		if (limit is double value && !double.IsFinite(value))
		{
			throw new ArgumentException(
				$"{name}: the limits must be finite numbers.",
				nameof(limit)
			);
		}
	}

	internal void CheckName(string name)
	{
		if (!ConditionSyntax.IsIdentifier(name))
		{
			throw new ArgumentException(
				$"\"{name}\" is not a valid name; use letters, digits and underscores, not starting with a digit.",
				nameof(name)
			);
		}

		if (ConditionSyntax.IsKeyword(name))
		{
			throw new ArgumentException(
				$"{name} is a reserved word and cannot be a slot or function name.",
				nameof(name)
			);
		}

		if (_slots.ContainsKey(name) || _functions.ContainsKey(name))
		{
			throw new ArgumentException($"The name {name} is already declared.", nameof(name));
		}
	}
}
