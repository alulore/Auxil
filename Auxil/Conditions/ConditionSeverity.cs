namespace Auxil.Conditions;

/// <summary>How serious a problem found in a condition is.</summary>
[PublicAPI]
public enum ConditionSeverity
{
	/// <summary>The condition cannot be used.</summary>
	Error,

	/// <summary>The condition works but is suspicious, such as one that can never be true.</summary>
	Warning,
}
