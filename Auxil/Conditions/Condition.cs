using System.Diagnostics.CodeAnalysis;

namespace Auxil.Conditions;

/// <summary>
/// A parsed and checked rule such as <c>hunger &gt; 0.6 and not busy and knows(rumour)</c>. Parsing finds mistakes
/// up front, with the same quality of messages as templates (suggestions for unknown names, type mismatches,
/// conditions that can never or always be true). Every unknown slot, function and value is reported and parsing
/// goes on past it; any other error, such as a syntax error or a type mismatch, stops parsing, so only the first
/// one is reported. It is immutable, so one instance can be checked from
/// many threads, each with its own <see cref="ConditionValues" />.
/// </summary>
/// <remarks>
/// Syntax: flags on their own, comparisons <c>== != &lt; &lt;= &gt; &gt;=</c> of a number slot with a number or another
/// number slot and of a text or one-of slot with quoted text or another slot, <c>in [a, b]</c> and <c>not in [a, b]</c>
/// (a number slot with numbers, a text or one-of slot with bare or quoted values), function calls such as
/// <c>knows(rumour)</c>, <c>and</c>, <c>or</c>, <c>not</c>, brackets, <c>true</c> and <c>false</c>. <c>and</c> and
/// <c>or</c> stop at the first clause that decides the result. Precedence is <c>not</c>, comparison, <c>and</c>, <c>or</c>.
/// </remarks>
[PublicAPI]
public sealed class Condition
{
	private readonly Expr _expression;
	private readonly string[] _names;

	private Condition(
		Expr expression,
		ConditionSchema schema,
		string[] names,
		IReadOnlyList<ConditionError> warnings
	)
	{
		_expression = expression;
		Schema = schema;
		_names = names;
		Warnings = warnings;
	}

	/// <summary>The schema the condition was parsed against.</summary>
	public ConditionSchema Schema { get; }

	/// <summary>Problems that did not stop the condition from parsing, such as one that can never be true.</summary>
	public IReadOnlyList<ConditionError> Warnings { get; }

	/// <summary>
	/// The slots and functions the condition reads, each once, in the order they first appear. A caller can use
	/// it to know what a rule depends on.
	/// </summary>
	public IReadOnlyList<string> Names => _names;

	/// <summary>
	/// Parses a condition, throwing a <see cref="ConditionException" /> that holds the errors: every unknown slot,
	/// function and value, and the first other error, since a syntax error or a type mismatch stops parsing.
	/// </summary>
	/// <param name="text">The condition text.</param>
	/// <param name="schema">The names the condition may use.</param>
	/// <param name="source">A name shown in error messages.</param>
	public static Condition Parse(string text, ConditionSchema schema, string? source = null)
	{
		if (
			TryParse(
				text,
				schema,
				out Condition? condition,
				out IReadOnlyList<ConditionError> errors,
				source
			)
		)
		{
			return condition;
		}

		throw new ConditionException(errors);
	}

	/// <summary>Parses a condition without throwing on bad text.</summary>
	/// <param name="text">The condition text.</param>
	/// <param name="schema">The names the condition may use.</param>
	/// <param name="condition">The condition, or null when there are errors.</param>
	/// <param name="errors">
	/// The problems found, warnings included, in text order: every unknown slot, function and value, and the first
	/// other error, since a syntax error or a type mismatch stops parsing.
	/// </param>
	/// <param name="source">A name shown in error messages.</param>
	/// <returns>True when the condition has no errors. Warnings may still be listed.</returns>
	public static bool TryParse(
		string text,
		ConditionSchema schema,
		[NotNullWhen(true)] out Condition? condition,
		out IReadOnlyList<ConditionError> errors,
		string? source = null
	)
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(schema);

		ConditionDiagnostics diagnostics = new(source);
		Expr? expression = text.AsSpan().Trim().IsEmpty
			? EmptyCondition(diagnostics)
			: ExpressionParser.Parse(text, 0, text.Length, schema, diagnostics);
		errors = [.. diagnostics.Errors.OrderBy(error => error.Position)];
		condition =
			expression is null || errors.Any(error => error.Severity == ConditionSeverity.Error)
				? null
				: new Condition(expression, schema, Collect(expression, schema), errors);

		return condition is not null;
	}

	/// <summary>Checks the condition with the values.</summary>
	/// <param name="values">The values, made for the same schema.</param>
	/// <exception cref="ArgumentException">The values were made for a different schema.</exception>
	public bool Check(ConditionValues values)
	{
		ArgumentNullException.ThrowIfNull(values);

		return ReferenceEquals(values.Schema, Schema)
			? _expression.Eval(values)
			: throw new ArgumentException(
				"The values were made for a different schema.",
				nameof(values)
			);
	}

	/// <summary>The condition in normal form, such as <c>hunger &gt; 0.6 and not busy and knows(rumour)</c>.</summary>
	public override string ToString() => ConditionLogic.ToText(_expression, Schema.SlotList);

	private static Expr? EmptyCondition(ConditionDiagnostics diagnostics)
	{
		diagnostics.Error(
			ConditionIssue.Syntax,
			"the condition is empty; write something like busy or hunger > 0.5",
			0
		);

		return null;
	}

	private static string[] Collect(Expr expression, ConditionSchema schema)
	{
		List<string> names = [];
		Visit(expression, schema, names);

		return [.. names.Distinct()];
	}

	private static void Visit(Expr expression, ConditionSchema schema, List<string> names)
	{
		if (expression.Kind == ExprKind.Call)
		{
			names.Add(expression.Function?.Name ?? string.Empty);
			names.AddRange(
				expression
					.Arguments.Where(arg => arg.Slot >= 0)
					.Select(arg => schema.SlotList[arg.Slot].Name)
			);
		}
		else if (
			expression.Kind
			is not (ExprKind.Constant or ExprKind.Not or ExprKind.And or ExprKind.Or)
		)
		{
			names.Add(schema.SlotList[expression.Slot].Name);

			if (expression.OtherSlot >= 0)
			{
				names.Add(schema.SlotList[expression.OtherSlot].Name);
			}
		}

		foreach (Expr operand in expression.Operands)
		{
			Visit(operand, schema, names);
		}
	}
}
