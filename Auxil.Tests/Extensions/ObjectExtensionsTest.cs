using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(ObjectExtensions))]
public sealed class ObjectExtensionsTest
{
	[Fact]
	public void DeepClone()
	{
		List<int> original = [1, 2, 3];

		List<int> clone = original.DeepClone();

		clone.ShouldBe(original);
		clone.ShouldNotBeSameAs(original);

		Cloneable original2 = new() { Value = "original", Items = [1, 2] };

		Cloneable clone2 = original2.DeepClone();

		clone2.Value.ShouldBe("original");
		clone2.Items.ShouldBe(new[] { 1, 2 });
		clone2.Items.ShouldNotBeSameAs(original2.Items);

		string? value = null;
		string? clone3 = value.DeepClone();

		clone3.ShouldBeNull();
	}

	[Fact]
	public void ShallowClone_CopiesValue()
	{
		Cloneable original = new() { Value = "original", Items = [1, 2] };

		Cloneable clone = original.ShallowClone();

		clone.Value.ShouldBe("original");
		clone.ShouldNotBeSameAs(original);
	}

	private sealed class Cloneable
	{
		public string Value { get; init; } = string.Empty;
		public List<int> Items { get; init; } = [];
	}
}
