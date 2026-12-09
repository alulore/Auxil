namespace Auxil.Conditions;

/// <summary>What a condition function argument may be.</summary>
[PublicAPI]
public enum ConditionArgKind
{
	/// <summary>The name of a flag slot.</summary>
	Flag,

	/// <summary>A number, or the name of a number slot.</summary>
	Number,

	/// <summary>Quoted text, or the name of a text or one-of slot.</summary>
	Text,

	/// <summary>One of a fixed set of values, written bare (<c>rumour</c>) or quoted.</summary>
	OneOf,
}
