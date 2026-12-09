using Auxil.Common;

namespace Auxil.Tests.Common;

/// <summary>Compares two saved tag states by stackability and by the tags and counts in order.</summary>
internal sealed class TagsStateComparer : IEqualityComparer<TagsState<string>>
{
	public bool Equals(TagsState<string>? x, TagsState<string>? y) =>
		x is not null
		&& y is not null
		&& x.IsStackable == y.IsStackable
		&& x.Entries.SequenceEqual(y.Entries);

	public int GetHashCode(TagsState<string> obj) => obj.Entries.Length;
}
