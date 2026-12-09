namespace Auxil.Templates;

internal sealed class TransformCall
{
	internal TransformCall(TransformInfo transform, TransformArg[] args)
	{
		Transform = transform;
		Args = args;
	}

	internal TransformInfo Transform { get; }

	internal TransformArg[] Args { get; }
}
