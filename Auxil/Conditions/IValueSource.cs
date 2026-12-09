namespace Auxil.Conditions;

internal interface IValueSource : IConditionValues
{
	bool FlagAt(int slot);

	double NumberAt(int slot);

	string TextAt(int slot);
}
