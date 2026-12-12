# Extensions

Small extension members for arrays, lists, stacks, dictionaries, enums, `DateTime`, `float`, XML elements and deep cloning, all in `Auxil.Extensions`. Reach for them to avoid the same three-line helper in every project. String, `StringBuilder`, `char` and `Regex` members are on the [Text](text.md) page, and the `System.Text.Json` helpers are on the [Json](json.md) page.

## Deep and shallow clone

`DeepClone` copies an object and everything it references. `ShallowClone` copies the object only, so nested objects are shared with the original. Both come from FastCloner and work on any type. A null source gives null. The examples use these two types:

```csharp
class Order
{
    public int Id { get; set; }
    public List<string> Lines { get; set; } = [];
    public Customer Customer { get; set; } = new();
}

class Customer
{
    public string Name { get; set; } = "";
}
```

```csharp
Order order = new() { Id = 1, Lines = ["tea"], Customer = new() { Name = "Ada" } };

Order deep = order.DeepClone() ?? throw new InvalidOperationException();
deep.Lines.Add("milk");
deep.Customer.Name = "Bob";
// order.Lines is ["tea"], order.Customer.Name is "Ada"

Order shallow = order.ShallowClone() ?? throw new InvalidOperationException();
shallow.Id = 2;
shallow.Lines.Add("milk");
shallow.Customer.Name = "Cy";
// order.Id is still 1, but order.Lines is ["tea", "milk"] and order.Customer.Name is "Cy"

Order? none = null;
none.DeepClone();   // null
```

## Lists

`Add` with several items, `AddIf`, `RemoveIfExists`, `ModifyElements` and `GetAndRemove` save a loop or a bounds check.

```csharp
using Auxil.Extensions;

List<int> list = [1];
list.Add(2, 3, 4);                    // [1, 2, 3, 4]
list.IsIndexValid(3);                 // true
list.IsIndexValid(4);                 // false

list.RemoveIfExists(10);              // does nothing
list.RemoveIfExists(0);               // [2, 3, 4]
list.AddIf(5, true);                  // [2, 3, 4, 5]
list.AddIf(6, false);                 // unchanged

list.ModifyElements(x => x * 10);     // [20, 30, 40, 50]
int first = list.GetAndRemove(0);     // 20, list is [30, 40, 50]
list.GetAndRemove(9);                 // throws ArgumentOutOfRangeException
```

`ReplaceAllIfType(type, newItem)` replaces every element whose exact runtime type is `type`. A subclass does not match.

```csharp
List<object> items = [1, "a", 2];
items.ReplaceAllIfType(typeof(int), 0);   // [0, "a", 0]
```

`IsNullOrEmpty` works on a nullable collection and `IsEmpty` on a non-generic `ICollection`.

```csharp
((List<int>?)null).IsNullOrEmpty();   // true
new List<int>().IsNullOrEmpty();      // true
```

### Join

`Join` joins an `IEnumerable<string>` with a separator, which defaults to a space.

```csharp
new[] { "a", "b" }.Join();        // "a b"
new[] { "a", "b" }.Join(", ");    // "a, b"
new[] { "a", "b" }.Join('-');     // "a-b"
```

### PrintContents

`PrintContents` renders lists and dictionaries, nested ones included, as text for logs and test messages. Pass `verticalPrint: true` for one item per line. A list with one item is padded with spaces, and an empty list is `[ ]`.

```csharp
new List<int> { 1, 2, 3 }.PrintContents();   // "[1, 2, 3]"
new List<int> { 1 }.PrintContents();         // "[ 1 ]"
new List<int>().PrintContents();             // "[ ]"

Dictionary<string, object> data = new() { ["id"] = 7, ["tags"] = new List<string> { "a", "b" } };
data.PrintContents();                        // "{ id: 7, tags: [a, b] }"
data.PrintContents(verticalPrint: true);
// {
//   id: 7,
//   tags: [
//     a,
//     b
//   ]
// }
```

An item that is null prints as `NULL`. An overload takes the indent width for nested collections.

## Arrays

`Add` and `AddRange` return a new array and leave the original alone.

```csharp
int[] numbers = [1, 2];
numbers.Add(3);              // [1, 2, 3]
numbers.Add(3, 4);           // [1, 2, 3, 4]
numbers.AddRange([9, 8]);    // [1, 2, 9, 8]
// numbers is still [1, 2]

new[] { 'a', 'b' }.ToStringArray();   // ["a", "b"]
```

## Dictionaries

`GetOrDefault` reads a value without a `TryGetValue` call. `Merge` returns a new dictionary and leaves both inputs unchanged. On a duplicate key the receiver's value wins unless you pass `overrideKey: true`.

```csharp
Dictionary<string, int> stock = new() { ["apple"] = 3 };
Dictionary<string, int> extra = new() { ["apple"] = 10, ["pear"] = 2 };

stock.GetOrDefault("apple", 0);            // 3
stock.GetOrDefault("pear", -1);            // -1
stock.Merge(extra);                        // apple=3, pear=2
stock.Merge(extra, overrideKey: true);     // apple=10, pear=2
```

## Stacks

```csharp
Stack<string> stack = new();
stack.PushRepeated("x", 3);   // stack.Count is 3
```

## Enums

`GetStringValue` reads the text from a `[StringValue]` attribute (namespace `Auxil.Attributes`). It returns an empty string for a member without the attribute. `ToInt` returns the underlying value as an `int`.

```csharp
enum Status
{
    [StringValue("Open for work")] Open = 1,
    Closed = 5,
}

Status.Open.GetStringValue();     // "Open for work"
Status.Closed.GetStringValue();   // ""
Status.Closed.ToInt();            // 5
```

Attribute lookups are cached per enum type, so repeated calls are cheap and safe from several threads. To turn a name back into a member, see `ToEnum` on the [Text](text.md) page.

## DateTime

```csharp
DateTime moment = new(2026, 12, 11, 14, 30, 0);
moment.GetDateOnly();   // 2026-12-11
moment.GetTimeOnly();   // 14:30
```

## Float

`ToInt` truncates toward zero. `Round(digits)` rounds to a number of fractional digits.

```csharp
2.9f.ToInt();        // 2
(-2.9f).ToInt();     // -2
3.14159f.Round(2);   // 3.14
```

## XML

`GetAttributeValue` returns an attribute's value, or null when the attribute is missing, so you do not have to null-check the attribute node.

```csharp
using System.Xml;

XmlDocument doc = new();
doc.LoadXml("<item id=\"7\" />");
XmlElement element = doc.DocumentElement ?? throw new InvalidOperationException();

element.GetAttributeValue("id");     // "7"
element.GetAttributeValue("name");   // null
```
