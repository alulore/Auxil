# Data

Typed ids and JSON data files. `Id<T>` gives every kind of thing its own key type, and `Registry<T>` loads a folder of JSON definitions, reports every mistake at once with file, line and column, and checks that definitions point at things that exist. Reach for it when an app, a game or a tool reads content that people edit by hand. The types live in `Auxil.Common` and `Auxil.Data`.

The examples use these types:

```csharp
using Auxil.Common;

[IdKind("product")]
public sealed class Product
{
    public Id<Product> Id { get; init; }
    public string Name { get; init; } = "";
    public int Stock { get; init; }
    public Id<Warehouse>? Warehouse { get; init; }
    public List<string> Tags { get; init; } = [];
}

public sealed class Warehouse
{
    public Id<Warehouse> Id { get; init; }
    public string City { get; init; } = "";
}
```

## Id&lt;T&gt;

An `Id<T>` is a readable key that names one thing of type `T`. `Id<Product>` and `Id<Warehouse>` are different types, so passing one where the other is expected does not compile. `T` is only a label and is never created.

```csharp
Id<Product> widget = Id<Product>.Parse("widget");
widget.Key;                       // "widget"
widget.ToDisplayString();         // "product:widget"
Id<Product>.Parse("base/gadget"); // "base/gadget": parts joined by '/', handy as a namespace
```

A key is one or more parts joined by `/`. Each part starts with a lower-case letter or a digit and continues with lower-case letters, digits, `-`, `_` and `.`. Parse throws `FormatException` with the first problem; `TryParse` returns false instead; `Problem` returns the message or `null` when the key is fine.

```csharp
Id<Product>.Problem("Widget");     // "id 'Widget' must be lower case, such as 'widget'"
Id<Product>.Problem("my widget");  // "id 'my widget' cannot contain white space; use '-' or '_'"
Id<Product>.Problem("widget/");    // "id 'widget/' cannot end with '/'"
Id<Product>.Problem("widget");     // null

Id<Product>.TryParse("a$b", out Id<Product> bad); // false; bad.IsEmpty is true
```

Equality, hashing and ordering are ordinal, so sorting ids gives the same order on every machine. `default(Id<T>)` is the empty id: its key is `""`, `IsEmpty` is true and it cannot be written to JSON.

The kind name comes from `[IdKind("product")]`. Without the attribute it is the type name in snake case, so `Id<StockLevel>.Kind` is `"stock_level"`. Error messages use the kind.

`Hash` is a number for seeding that is the same on every run and machine (it is `StableHash.Of(Key)`, see [Randomness](randomness.md)). The kind is not part of it.

```csharp
widget.Hash; // 17758244560980127983
```

### JSON

In JSON an id is a plain string, also when it is a dictionary key.

```csharp
System.Text.Json.JsonSerializer.Serialize(widget);                                  // "widget"
System.Text.Json.JsonSerializer.Serialize(new Dictionary<Id<Product>, int> { [widget] = 3 }); // {"widget":3}
System.Text.Json.JsonSerializer.Deserialize<Id<Product>>("\"gadget\"");             // gadget
```

## Registry&lt;T&gt;.Load

`Registry<T>.Load` reads every `.json` file in a folder and its subfolders, in path order. A file holds one definition object or an array of them. Each definition needs a property named `id` of type `Id<T>`, where `T` is the definition type itself. Do not mark it `required`, so that a missing id is reported with its position like any other error.

Definitions are read with System.Text.Json using camel-case names, case-insensitive matching, enum names as text, and comments and trailing commas allowed.

```json
{ "id": "widget", "name": "Widget", "stock": 40, "warehouse": "north", "tags": ["small"] }
```

```csharp
RegistryLoadResult<Product> result = Registry<Product>.Load("data/products");
Registry<Product> products = result.Registry ?? throw new InvalidOperationException();   // Registry is null when there were errors

products.Count;                  // 2
products.Ids;                    // base/gadget, widget (ordered)
products.Get(widget).Name;       // "Widget"
products.Contains(widget);       // true
products.TryGet(Id<Product>.Parse("nope"), out _); // false
```

`All` lists every definition and `Ids` every id, both ordered by id. A registry never changes after loading, so it is safe to share between threads.

## Every error at once

Loading does not stop at the first problem. Invalid JSON, a definition that is not an object, a missing, invalid or duplicate id, an unknown property and a value of the wrong type are all collected with file, line and column. With any error there is no registry: `Registry` is null and `IsSuccess` is false.

```csharp
RegistryLoadResult<Product> broken = Registry<Product>.Load("data/broken");
broken.IsSuccess;           // false
Console.WriteLine(broken);  // one error per line:
// id 'Bolt' must be lower case, such as 'bolt' in data/broken/bad.json:2:9
// duplicate product id 'widget' in data/broken/bad2.json:1:41. First defined in data/broken/bad2.json:1:3.
// expected an object, found a number in data/broken/bad2.json:1:78
// invalid JSON: Expected start of a property name or value, but instead reached end of data in data/broken/syntax.json:2:1
// 'stock' must be a whole number, but got "ten" in data/broken/type.json:3:12
// unknown property 'nam' in product in data/broken/typo.json:1:17. Did you mean 'name'?
```

`broken.Errors` holds the same problems as `RegistryError` values: `Message`, `Location` (`File`, `Line`, `Column`) and an optional `Hint` such as `Did you mean 'name'?`. Columns count characters, not bytes. A missing folder is an error too, with a line and column of 0:

```csharp
Console.WriteLine(Registry<Product>.Load("data/missing")); // the folder does not exist in data/missing
```

Unknown properties are an error by default, which catches typos. Set `AllowUnknownProperties` to ignore them:

```csharp
RegistryOptions lenient = new() { AllowUnknownProperties = true };
Registry<Product>.Load("data/broken", lenient);   // no longer reports 'nam'
```

### Looking up a missing id

`Get` throws `KeyNotFoundException`. The message suggests a similar id when there is one.

```csharp
products.Get(Id<Product>.Parse("widgit")); // There is no product 'widgit'. Did you mean 'widget'?
products.Get(Id<Product>.Parse("zzz"));    // There is no product 'zzz'.
```

## Checking references with RegistrySet

Definitions often point at each other: a product has a `warehouse`. `Registry<T>.Load` remembers every `Id<U>` it reads inside a definition, wherever it sits (a property, a list, a dictionary key or value, a nested object), with its line and column. `RegistrySet.Validate` then checks that each one exists.

```json
{
  "id": "lost",
  "name": "Lost item",
  "warehouse": "nort"
}
```

```csharp
Registry<Warehouse> warehouses = Registry<Warehouse>.Load("data/warehouses").Registry ?? throw new InvalidOperationException();
Registry<Product> lost = Registry<Product>.Load("data/refs").Registry ?? throw new InvalidOperationException();

foreach (RegistryError error in new RegistrySet(lost, warehouses).Validate())
{
    Console.WriteLine(error);
}
// unknown warehouse 'nort' in data/refs/lost.json:4:16. Did you mean 'north'?
```

If the set has no registry for the target kind, the hint says so:

```csharp
new RegistrySet(lost).Validate();
// unknown warehouse 'nort' in data/refs/lost.json:4:16. This set has no registry of warehouse definitions.
```

`Validate` returns an empty list when everything is fine. `RegistrySet.Get<T>()` returns the registry for a type and throws if the set has none. Two registries for the same type throw `ArgumentException` when the set is made.

## Reloading with Watch

`Registry<T>.Watch` loads the folder and keeps it up to date. When files change, the folder is read again after a short quiet period (`RegistryOptions.Debounce`, 100 ms by default). A good reload replaces `Current`; a reload with errors keeps the old registry, so readers always see a complete, valid one. Dispose the watcher when done. The folder must exist.

```csharp
using RegistryWatcher<Warehouse> watcher = Registry<Warehouse>.Watch(
    "data/warehouses",
    result => Console.WriteLine("reloaded: " + result)); // called on a background thread; keep it fast

watcher.Current;      // the latest valid registry, or null if the first load failed
watcher.LastResult;   // the most recent load, with its errors if it failed
watcher.Reload();     // load now instead of waiting for a file change
```

After a bad edit the callback receives the errors and `Current` stays as it was:

```
reloaded: id 'South' must be lower case, such as 'south' in <folder>/b.json:1:9
```

After the file is fixed, the next reload reports `ok` and `Current` has the new data. A `RegistrySet` is a snapshot, so make a new one from the new registries after a reload.
