namespace Auxil.Conditions;

/// <summary>
/// The named values a condition reads. A <see cref="ConditionValues" /> and the values of a template schema are both
/// this, so a <see cref="ConditionFunction" /> can look up any slot by name.
/// </summary>
[PublicAPI]
public interface IConditionValues
{
	/// <summary>The value of a flag slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <exception cref="ArgumentException">There is no such flag slot.</exception>
	bool GetFlag(string name);

	/// <summary>The value of a number slot. A number that was never set is NaN.</summary>
	/// <param name="name">The slot name.</param>
	/// <exception cref="ArgumentException">There is no such number slot.</exception>
	double GetNumber(string name);

	/// <summary>The value of a text or one-of slot. Text that was never set is empty.</summary>
	/// <param name="name">The slot name.</param>
	/// <exception cref="ArgumentException">There is no such text or one-of slot.</exception>
	string GetText(string name);
}
