namespace Auxil.Language.Rbnf;

/// <summary>One piece of a compiled rule. Targets are rule set indexes; -1 is the rule's own rule set.</summary>
internal readonly struct RbnfPart
{
	private RbnfPart(RbnfPartKind kind, string text, int target, bool flag, string?[]? forms)
	{
		Kind = kind;
		Text = text;
		Target = target;
		Flag = flag;
		Forms = forms;
	}

	/// <summary>What the piece does.</summary>
	public RbnfPartKind Kind { get; }

	/// <summary>The text of a literal.</summary>
	public string Text { get; }

	/// <summary>The rule set index, or the rule index for <see cref="RbnfPartKind.RemainderOfRule" />.</summary>
	public int Target { get; }

	/// <summary>Digits: grouped. Plural: ordinal instead of cardinal.</summary>
	public bool Flag { get; }

	/// <summary>The plural words, indexed by <see cref="PluralCategory" />. Null entries fall back to Other.</summary>
	public string?[]? Forms { get; }

	/// <summary>Fixed text.</summary>
	public static RbnfPart Literal(string text) => new(RbnfPartKind.Literal, text, -1, false, null);

	/// <summary>The quotient, spelled by a rule set.</summary>
	public static RbnfPart Quotient(int target = -1) =>
		new(RbnfPartKind.Quotient, "", target, false, null);

	/// <summary>The remainder, spelled by a rule set.</summary>
	public static RbnfPart Remainder(int target = -1) =>
		new(RbnfPartKind.Remainder, "", target, false, null);

	/// <summary>The remainder, spelled by the rule at an index of the same rule set.</summary>
	public static RbnfPart RemainderOfRule(int ruleIndex) =>
		new(RbnfPartKind.RemainderOfRule, "", ruleIndex, false, null);

	/// <summary>The whole number, spelled by a rule set.</summary>
	public static RbnfPart Same(int target = -1) => new(RbnfPartKind.Same, "", target, false, null);

	/// <summary>The number in digits.</summary>
	public static RbnfPart Digits(bool grouped) => new(RbnfPartKind.Digits, "", -1, grouped, null);

	/// <summary>A word chosen by plural category.</summary>
	public static RbnfPart Plural(bool ordinal, string?[] forms) =>
		new(RbnfPartKind.Plural, "", -1, ordinal, forms);
}
