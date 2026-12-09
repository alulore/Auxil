using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace Auxil.Language.Rbnf;

/// <summary>
/// Spells numbers with the generated CLDR rule-based number format rules, following the ICU
/// rules: the last rule whose base value is not above the number is used, text in brackets is
/// split into two rules by the generator, and substitutions spell the quotient and the remainder.
/// Only whole numbers are supported. The engine is immutable and safe to share between threads.
/// </summary>
internal sealed class RbnfEngine
{
	private const int MAX_DEPTH = 64;
	private const int MAX_CACHED_CAPACITY = 1024;
	private const int GROUP_SIZE = 3;
	private const int DIGIT_BUFFER_SIZE = 24;

	[ThreadStatic]
	private static StringBuilder? _cachedBuilder;

	private readonly RbnfLanguageData _data;
	private readonly PluralRule _cardinal;
	private readonly PluralRule _ordinal;
	private readonly FrozenDictionary<string, int> _publicSets;

	/// <summary>Creates an engine over the rule sets of one language.</summary>
	/// <param name="data">The generated rule sets.</param>
	/// <param name="cardinal">The cardinal plural rule of the language.</param>
	/// <param name="ordinal">The ordinal plural rule of the language.</param>
	public RbnfEngine(RbnfLanguageData data, PluralRule cardinal, PluralRule ordinal)
	{
		_data = data;
		_cardinal = cardinal;
		_ordinal = ordinal;
		_publicSets = data
			.RuleSets.Select((set, index) => (set, index))
			.Where(x => x.set.IsPublic)
			.ToFrozenDictionary(x => x.set.Name, x => x.index, StringComparer.Ordinal);
		PublicNames = [.. _publicSets.Keys.Order(StringComparer.Ordinal)];
	}

	/// <summary>The names of the public rule sets, in alphabetical order.</summary>
	public IReadOnlyList<string> PublicNames { get; }

	/// <summary>The index of a public rule set, or -1 when the language does not have it.</summary>
	public int Find(string name) => _publicSets.GetValueOrDefault(name, -1);

	/// <summary>The index of the first of these public rule sets that exists, or -1.</summary>
	public int FindFirst(params ReadOnlySpan<string> names)
	{
		foreach (string name in names)
		{
			int index = Find(name);

			if (index >= 0)
			{
				return index;
			}
		}

		return -1;
	}

	/// <summary>The index of the first public rule set (alphabetically) whose name starts with a prefix, or -1.</summary>
	public int FindFirstWithPrefix(string prefix)
	{
		string? name = PublicNames.FirstOrDefault(n =>
			n.StartsWith(prefix, StringComparison.Ordinal)
		);
		return name is null ? -1 : Find(name);
	}

	/// <summary>A number in digits with the group separator of the language. Negative numbers start with a hyphen.</summary>
	public string Digits(long number)
	{
		StringBuilder builder = new();
		bool negative = number < 0;
		AppendDigits(
			builder,
			negative,
			negative ? (ulong)(-(number + 1)) + 1 : (ulong)number,
			true
		);
		return builder.ToString();
	}

	/// <summary>Spells a number with a rule set.</summary>
	/// <param name="ruleSet">The rule set index from <see cref="Find" />.</param>
	/// <param name="number">The number.</param>
	public string Format(int ruleSet, long number)
	{
		bool negative = number < 0;
		ulong magnitude = negative ? (ulong)(-(number + 1)) + 1 : (ulong)number;
		StringBuilder builder = _cachedBuilder ?? new StringBuilder();
		_cachedBuilder = null;
		builder.Clear();

		Append(builder, _data.RuleSets[ruleSet], negative, magnitude, 0);
		string result = builder.ToString();

		if (builder.Capacity <= MAX_CACHED_CAPACITY)
		{
			_cachedBuilder = builder;
		}

		return result;
	}

	private void Append(
		StringBuilder builder,
		RbnfRuleSet set,
		bool negative,
		ulong magnitude,
		int depth
	)
	{
		if (depth > MAX_DEPTH)
		{
			return;
		}

		if (negative && set.Negative is { } negativeRule)
		{
			Apply(builder, set, negativeRule, false, magnitude, depth);
			return;
		}

		int index = FindRule(set.Rules, magnitude);

		if (index >= 0)
		{
			Apply(builder, set, set.Rules[index], negative, magnitude, depth);
		}
	}

	private static int FindRule(RbnfRule[] rules, ulong magnitude)
	{
		int low = 0;
		int high = rules.Length;

		while (low < high)
		{
			int middle = (low + high) >>> 1;

			if (rules[middle].BaseValue <= magnitude)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}

		int index = low - 1;

		if (index < 0 || rules[index].BaseValue == magnitude)
		{
			return index;
		}

		return rules[index].RollBack && magnitude % rules[index].Divisor == 0 ? index - 1 : index;
	}

	private void Apply(
		StringBuilder builder,
		RbnfRuleSet set,
		RbnfRule rule,
		bool negative,
		ulong magnitude,
		int depth
	)
	{
		foreach (RbnfPart part in rule.Parts)
		{
			switch (part.Kind)
			{
				case RbnfPartKind.Literal:
					builder.Append(part.Text);
					break;
				case RbnfPartKind.Quotient:
					Append(builder, Target(set, part), false, magnitude / rule.Divisor, depth + 1);
					break;
				case RbnfPartKind.Remainder:
					Append(builder, Target(set, part), false, magnitude % rule.Divisor, depth + 1);
					break;
				case RbnfPartKind.RemainderOfRule:
					Apply(
						builder,
						set,
						set.Rules[part.Target],
						false,
						magnitude % rule.Divisor,
						depth + 1
					);
					break;
				case RbnfPartKind.Same:
					Append(builder, Target(set, part), negative, magnitude, depth + 1);
					break;
				case RbnfPartKind.Digits:
					AppendDigits(builder, negative, magnitude, part.Flag);
					break;
				case RbnfPartKind.Plural:
					AppendPlural(builder, part, magnitude / rule.Divisor);
					break;
			}
		}
	}

	private RbnfRuleSet Target(RbnfRuleSet owner, RbnfPart part) =>
		part.Target < 0 ? owner : _data.RuleSets[part.Target];

	private void AppendPlural(StringBuilder builder, RbnfPart part, ulong count)
	{
		PluralRule rule = part.Flag ? _ordinal : _cardinal;
		PluralCategory category = rule(PluralOperands.From(count));
		string?[] forms = part.Forms ?? [];
		string? form = forms[(int)category] ?? forms[(int)PluralCategory.Other];
		builder.Append(form);
	}

	private void AppendDigits(StringBuilder builder, bool negative, ulong magnitude, bool grouped)
	{
		Span<char> digits = stackalloc char[DIGIT_BUFFER_SIZE];
		magnitude.TryFormat(digits, out int written, default, CultureInfo.InvariantCulture);

		if (negative)
		{
			builder.Append('-');
		}

		for (int i = 0; i < written; i++)
		{
			if (grouped && i > 0 && (written - i) % GROUP_SIZE == 0)
			{
				builder.Append(_data.GroupSeparator);
			}

			builder.Append(digits[i]);
		}
	}
}
