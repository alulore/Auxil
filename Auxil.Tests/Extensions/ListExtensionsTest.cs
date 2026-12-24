using System.Collections;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(ListExtensions))]
public sealed class ListExtensionsTest
{
	[Fact]
	public void GetAndRemove()
	{
		List<int> list = [1, 2, 3];

		int removed = list.GetAndRemove(1);

		removed.ShouldBe(2);
		list.ShouldBe(new[] { 1, 3 });

		List<int> list2 = [1, 2, 3];

		list2.GetAndRemove(0).ShouldBe(1);
		list2.ShouldBe(new[] { 2, 3 });

		List<int> list3 = [1, 2, 3];

		list3.GetAndRemove(2).ShouldBe(3);
		list3.ShouldBe(new[] { 1, 2 });
	}

	[Fact]
	public void GetAndRemove_ThrowsForNegativeIndex()
	{
		List<int> list = [1, 2, 3];

		Should.Throw<ArgumentOutOfRangeException>(() => list.GetAndRemove(-1));
	}

	[Fact]
	public void RemoveIfExists()
	{
		IList list = new List<int> { 1, 2, 3 };

		list.RemoveIfExists(1);

		list.ShouldBe(new[] { 1, 3 });

		IList list2 = new List<int> { 1, 2, 3 };

		list2.RemoveIfExists(-1);

		list2.ShouldBe(new[] { 1, 2, 3 });

		IList list3 = new List<int> { 1, 2, 3 };

		list3.RemoveIfExists(5);

		list3.ShouldBe(new[] { 1, 2, 3 });
	}

	[Fact]
	public void Join()
	{
		List<string> values = ["a", "b", "c"];

		values.Join(", ").ShouldBe("a, b, c");
		values.Join().ShouldBe("a b c");

		List<string> values2 = ["a", "b", "c"];

		values2.Join('-').ShouldBe("a-b-c");

		string[] array = ["x", "y"];

		array.Join('|').ShouldBe("x|y");
	}

	[Fact]
	public void ModifyElements_TransformsListInPlace()
	{
		List<int> list = [1, 2, 3];

		list.ModifyElements(value => value * 10);

		list.ShouldBe(new[] { 10, 20, 30 });
	}

	[Fact]
	public void IsEmpty()
	{
		List<int> list = [];

		list.IsEmpty.ShouldBeTrue();
		list.Add(1);
		list.IsEmpty.ShouldBeFalse();

		Dictionary<string, int> dictionary = [];

		dictionary.IsEmpty.ShouldBeTrue();
		dictionary["a"] = 1;
		dictionary.IsEmpty.ShouldBeFalse();

		int[] array = [];

		array.IsEmpty.ShouldBeTrue();
	}

	[Fact]
	public void IsNullOrEmpty_IsTrueForNullEmptyAndFalseForContent()
	{
		List<int>? nullList = null;
		List<int> emptyList = [];
		List<int> populatedList = [1];

		nullList.IsNullOrEmpty().ShouldBeTrue();
		emptyList.IsNullOrEmpty().ShouldBeTrue();
		populatedList.IsNullOrEmpty().ShouldBeFalse();
	}

	[Fact]
	public void PrintContents()
	{
		List<int> list = [];

		list.PrintContents().ShouldBe("[ ]");

		List<int> list2 = [1];

		list2.PrintContents().ShouldBe("[ 1 ]");

		List<int> list3 = [1, 2, 3];

		list3.PrintContents().ShouldBe("[1, 2, 3]");

		Dictionary<string, int> dictionary = [];

		dictionary.PrintContents().ShouldBe("{ }");

		Dictionary<string, int> dictionary2 = new() { ["a"] = 1, ["b"] = 2 };

		dictionary2.PrintContents().ShouldBe("{ a: 1, b: 2 }");

		Dictionary<string, int> dictionary3 = new() { ["a"] = 1, ["b"] = 2 };

		dictionary3.PrintContents(verticalPrint: true).ShouldBe("{\n  a: 1,\n  b: 2\n}");

		HashSet<int> set = [1, 2];

		set.PrintContents().ShouldContain("HashSet");
	}

	[Fact]
	public void PrintContents_MultipleItemsVertical()
	{
		List<int> list = [1, 2];

		list.PrintContents(verticalPrint: true).ShouldBe("[\n  1,\n  2\n]");

		List<object> list2 = [new List<int> { 1, 2 }, 3];

		list2.PrintContents().ShouldBe("[[1, 2], 3]");

		List<object?> list3 = [null];

		list3.PrintContents().ShouldBe("[ NULL ]");

		Dictionary<string, object> dictionary = new()
		{
			["a"] = new List<int> { 1, 2 },
		};

		dictionary.PrintContents().ShouldBe("{ a: [1, 2] }");

		Dictionary<string, object> dictionary2 = new()
		{
			["outer"] = new List<int> { 1, 2 },
		};

		dictionary2
			.PrintContents(verticalPrint: true)
			.ShouldBe("{\n  outer: [\n    1,\n    2\n  ]\n}");
	}

	[Fact]
	public void PrintContents_ListWithDictionaryItem()
	{
		List<object> list = [new Dictionary<string, int> { ["a"] = 1 }];

		list.PrintContents().ShouldBe("[ { a: 1 } ]");
	}

	[Fact]
	public void Add_AddsAllArguments()
	{
		List<int> list = [1];

		list.Add(2, 3, 4);

		list.ShouldBe(new[] { 1, 2, 3, 4 });
	}

	[Fact]
	public void AddIf()
	{
		IList list = new List<int> { 1 };

		list.AddIf(2, condition: true);

		list.ShouldBe(new[] { 1, 2 });

		IList list2 = new List<int> { 1 };

		list2.AddIf(2, condition: false);

		list2.ShouldBe(new[] { 1 });
	}

	[Fact]
	public void ReplaceAllIfType()
	{
		IList list = new List<object> { 1, "text", 2 };

		list.ReplaceAllIfType(typeof(int), "number");

		list.ShouldBe(new object[] { "number", "text", "number" });

		IList list2 = new List<object> { "text" };

		list2.ReplaceAllIfType(typeof(object), "replaced");

		list2.ShouldBe(new object[] { "text" });

		IList list3 = new List<object?> { null, 1 };

		list3.ReplaceAllIfType(typeof(int), "x");

		list3.ShouldBe(new object?[] { null, "x" });
	}

	[Fact]
	public void ReplaceAllIfType_EmptyListIsNoOp()
	{
		IList list = new List<object>();

		list.ReplaceAllIfType(typeof(int), "x");

		list.ShouldBe(Array.Empty<object>());
	}

	[Fact]
	public void IsIndexValid() =>
		Cases.Each(
			(int index, bool expected) =>
			{
				List<int> list = [1, 2, 3];

				list.IsIndexValid(index).ShouldBe(expected);
			},
			[(0, true), (-1, false), (3, false)]
		);
}
