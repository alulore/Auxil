namespace Auxil.Templates;

internal sealed class TransformInfo
{
	internal TransformInfo(int id, string name, int argCount, TemplateTransform function)
	{
		Id = id;
		Name = name;
		ArgCount = argCount;
		Function = function;
	}

	internal int Id { get; }

	internal string Name { get; }

	internal int ArgCount { get; }

	internal TemplateTransform Function { get; }

	internal PersonTransform? Person { get; init; }
}
