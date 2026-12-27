using System.Diagnostics.CodeAnalysis;
using Auxil.Conditions;

namespace Auxil.Formulas;

/// <summary>
/// A calculation written as text, such as <c>10 + level * 2</c>, that is parsed and checked once and then worked out as
/// often as you like. Mistakes are found when it is parsed, with a suggestion for a misspelled name, so a formula in a
/// data file fails when the file is loaded and not in the middle of a game. It is immutable, so one instance can be used
/// from many threads, each with its own <see cref="FormulaValues" />. The same numbers give the same result on every
/// machine.
/// </summary>
/// <remarks>
/// Syntax: numbers, declared names, <c>+ - * /</c>, brackets, a minus in front, and function calls. <c>*</c> and
/// <c>/</c> go before <c>+</c> and <c>-</c>. The built-in functions are <c>min</c>, <c>max</c>, <c>clamp(value, low, high)</c>,
/// <c>round</c> (halves go away from 0), <c>floor</c>, <c>ceil</c>, <c>abs</c>, <c>sqrt</c> and <c>pow(base, exponent)</c>.
/// </remarks>
/// <example>
/// <code>
/// FormulaSchema schema = new FormulaSchema().Number("level");
/// Formula damage = Formula.Parse("10 + level * 2", schema);
///
/// double hit = damage.Value(new FormulaValues(schema).Set("level", 5));   // 20
/// </code>
/// </example>
[PublicAPI]
public sealed class Formula
{
	private readonly FormulaNode _root;
	private readonly IReadOnlyList<ConditionSlot> _slots;

	private Formula(FormulaNode root, FormulaSchema schema, IReadOnlyList<ConditionSlot> slots)
	{
		_root = root;
		_slots = slots;
		Schema = schema;
		Names = [.. slots.Select(slot => slot.Name)];
	}

	/// <summary>The schema the formula was parsed against.</summary>
	public FormulaSchema Schema { get; }

	/// <summary>The numbers the formula reads, each once, in the order they first appear.</summary>
	public IReadOnlyList<string> Names { get; }

	/// <summary>
	/// Parses a formula, throwing a <see cref="FormulaException" /> that holds the errors: every unknown name and wrong
	/// call, and the first syntax error, since that stops parsing.
	/// </summary>
	/// <param name="text">The formula text.</param>
	/// <param name="schema">The names the formula may use.</param>
	/// <param name="source">A name shown in error messages, such as the file it came from.</param>
	public static Formula Parse(string text, FormulaSchema schema, string? source = null) =>
		TryParse(text, schema, out Formula? formula, out IReadOnlyList<FormulaError> errors, source)
			? formula
			: throw new FormulaException(errors);

	/// <summary>Parses a formula without throwing on bad text.</summary>
	/// <param name="text">The formula text.</param>
	/// <param name="schema">The names the formula may use.</param>
	/// <param name="formula">The formula, or null when there are errors.</param>
	/// <param name="errors">The problems found, in text order; empty when there are none.</param>
	/// <param name="source">A name shown in error messages, such as the file it came from.</param>
	/// <returns>True when the formula has no errors.</returns>
	public static bool TryParse(
		string text,
		FormulaSchema schema,
		[NotNullWhen(true)] out Formula? formula,
		out IReadOnlyList<FormulaError> errors,
		string? source = null
	)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(schema);

		FormulaParser parser = new(text, schema, source);
		FormulaNode? root = parser.Parse();
		errors = [.. parser.Errors.OrderBy(error => error.Position)];
		formula = root is null ? null : new Formula(root, schema, parser.Slots);

		return formula is not null;
	}

	/// <summary>Works out the formula.</summary>
	/// <param name="values">The numbers, made for the same schema. Every name in <see cref="Names" /> must be set.</param>
	/// <exception cref="ArgumentException">The values were made for a different schema, or a number the formula reads is not set.</exception>
	/// <exception cref="ArithmeticException">The result is not a finite number, such as after dividing by 0.</exception>
	public double Value(FormulaValues values)
	{
		ArgumentNullException.ThrowIfNull(values);

		double result = Evaluate(values);

		return double.IsFinite(result)
			? result
			: throw new ArithmeticException(
				$"{this} has no finite result with {string.Join(", ", _slots.Select(slot => $"{slot.Name} = {ConditionSyntax.FormatNumber(values.At(slot.Id))}"))}."
			);
	}

	/// <summary>Works out the formula, returning false instead of throwing when there is no finite result, such as after dividing by 0.</summary>
	/// <param name="values">The numbers, made for the same schema. Every name in <see cref="Names" /> must be set.</param>
	/// <param name="result">The result, or 0 when there is none.</param>
	/// <exception cref="ArgumentException">The values were made for a different schema, or a number the formula reads is not set.</exception>
	public bool TryValue(FormulaValues values, out double result)
	{
		ArgumentNullException.ThrowIfNull(values);

		result = Evaluate(values);

		if (double.IsFinite(result))
		{
			return true;
		}

		result = 0.0;

		return false;
	}

	/// <summary>The formula in normal form, such as <c>10 + level * 2</c>, with brackets only where they are needed.</summary>
	public override string ToString() => _root.ToText();

	private double Evaluate(FormulaValues values)
	{
		if (!ReferenceEquals(values.Schema, Schema))
		{
			throw new ArgumentException(
				"The values were made for a different schema.",
				nameof(values)
			);
		}

		foreach (ConditionSlot slot in _slots)
		{
			if (double.IsNaN(values.At(slot.Id)))
			{
				throw new ArgumentException(
					$"{slot.Name} is not set, and {this} reads it.",
					nameof(values)
				);
			}
		}

		return _root.Evaluate(values);
	}
}
