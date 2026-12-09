namespace Auxil.Templates;

internal sealed class SlotRef
{
	internal SlotRef(SlotInfo slot)
	{
		Slot = slot;
	}

	internal SlotInfo Slot { get; }

	internal int Property { get; set; } = -1;

	internal PersonMember Member { get; set; }

	internal List<TransformCall> Calls { get; } = [];

	internal DimKey Key => new(Slot.Id, Property);
}
