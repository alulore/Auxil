namespace Auxil.Language.Rbnf;

/// <summary>What a piece of a rule's text does when the rule is applied.</summary>
internal enum RbnfPartKind : byte
{
	/// <summary>Fixed text.</summary>
	Literal,

	/// <summary>The number divided by the rule's divisor, spelled by a rule set (<c>&lt;&lt;</c>).</summary>
	Quotient,

	/// <summary>The number modulo the rule's divisor, spelled by a rule set (<c>&gt;&gt;</c>).</summary>
	Remainder,

	/// <summary>The remainder, spelled by another rule of the same rule set (<c>&gt;&gt;&gt;</c>).</summary>
	RemainderOfRule,

	/// <summary>The whole number, spelled by a rule set (<c>=%set=</c>).</summary>
	Same,

	/// <summary>The number written in digits (<c>=#,##0=</c>).</summary>
	Digits,

	/// <summary>A word chosen by the plural category of the quotient (<c>$(cardinal,...)$</c>).</summary>
	Plural,
}
