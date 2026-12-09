namespace Auxil.Conditions;

internal sealed class ConditionFunctionInfo
{
	internal ConditionFunctionInfo(string name, ConditionArg[] args, ConditionFunction function)
	{
		Name = name;
		Args = args;
		Function = function;
	}

	internal string Name { get; }

	internal ConditionArg[] Args { get; }

	internal ConditionFunction Function { get; }
}
