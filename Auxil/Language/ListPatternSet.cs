namespace Auxil.Language;

/// <summary>The list patterns of one language.</summary>
/// <param name="And">The "A, B, and C" pattern.</param>
/// <param name="Or">The "A, B, or C" pattern.</param>
/// <param name="Unit">The pattern for values without a conjunction.</param>
internal sealed record ListPatternSet(ListPattern And, ListPattern Or, ListPattern Unit)
{
	/// <summary>The pattern of a style.</summary>
	public ListPattern Of(ListStyle style) =>
		style switch
		{
			ListStyle.And => And,
			ListStyle.Or => Or,
			ListStyle.Unit => Unit,
			_ => throw new ArgumentOutOfRangeException(nameof(style), style, "Unknown list style."),
		};
}
