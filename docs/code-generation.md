# Code Generation

`Auxil.CodeGeneration` builds source code from C# with a fluent, typed API. You describe classes, methods, fields and statements, then render the result as C#, TypeScript or GDScript. Reach for it when a tool needs to emit source files, such as API clients, bindings or scaffolding.

Everything lives under `Auxil.CodeGeneration.Common`, in these namespaces:

| Namespace | Contents |
| --- | --- |
| `.Builders` | `CodeBuilder<TLanguage>`, `BodyBuilder<TLanguage>`, `CodeBuilderException` |
| `.Builders.Scopes` | `FileScope`, `ClassScope`, `MethodScope` and the other scopes, plus the feature extensions |
| `.Languages` | `CSharp`, `TypeScript`, `GDScript` |
| `.Model` | `CodeTypes`, `CodeType`, `CodeFile` and the other model nodes |
| (root) | `CodeBuilderOptions`, `BraceStyle` |

## CodeBuilder

A `CodeBuilder<TLanguage>` builds one file in one language. Call `File(name)` to get a `FileScope`, build the content, close it with `EndFile()`, then call `Render()` to get the text.

```csharp
using Auxil.CodeGeneration.Common;
using Auxil.CodeGeneration.Common.Builders;
using Auxil.CodeGeneration.Common.Builders.Scopes;
using Auxil.CodeGeneration.Common.Languages;
using Auxil.CodeGeneration.Common.Model;

CodeBuilder<CSharp> code = new();
code.File("OrderRepository.cs")
    .Import("System.Collections.Generic")
    .Namespace("Shop.Orders")
    .Enum("OrderStatus")
    .Member("Open")
    .Member("Shipped", "2")
    .EndEnum()
    .Class("OrderRepository")
    .Doc("Stores orders in memory.")
    .Public()
    .Generic("T", "class")
    .Implements("IRepository<T>")
    .Field("_items", "List<T>", "[]")
    .Private()
    .Readonly()
    .EndField()
    .Property("Count", CodeTypes.Int)
    .Public()
    .GetOnly()
    .EndProperty()
    .Method("Add")
    .Public()
    .Parameter("item", "T")
    .Returns(CodeTypes.Void)
    .Doc("Adds an item.")
    .Body(b => b
        .If("_items.Count >= 100", i => i.Throw("new InvalidOperationException(\"Full\")"))
        .Line("_items.Add(item);"))
    .EndMethod()
    .EndClass()
    .EndNamespace()
    .EndFile();

string text = code.Render();
```

`text` holds this:

<!-- output -->
```csharp
using System.Collections.Generic;

namespace Shop.Orders;

enum OrderStatus
{
    Open,
    Shipped = 2
}

/// Stores orders in memory.
public class OrderRepository<T> : IRepository<T> where T : class
{
    private readonly List<T> _items = [];
    public int Count { get; }

    /// Adds an item.
    public void Add(T item)
    {
        if (_items.Count >= 100)
        {
            throw new InvalidOperationException("Full");
        }
        _items.Add(item);
    }
}
```

The generator writes what you give it. Names, default values, conditions and `Line(...)` text are raw strings, so it does not check that the output compiles or add `using` directives for you.

`Render()` can be called again and returns the same text. `ToString()` renders too.

The builder holds a single file. Calling `File()` twice throws `CodeBuilderException` ("A file is already open."), as does `Render()` before `File()` or before `EndFile()`.

## Scopes

Every construct returns its own scope type, and each scope only offers methods that make sense there. A field scope has `Nullable()` and `EndField()`, a method scope has `Parameter`, `Returns`, `Body` and `EndMethod()`. Every scope has `End()`, which returns to the parent, and an `EndXxx()` alias with the same effect. Using a method in the wrong place is a compile error.

The scopes are `FileScope`, `NamespaceScope`, `ClassScope`, `InterfaceScope`, `EnumScope`, `FieldScope`, `PropertyScope`, `MethodScope`, `FunctionScope`, `ConstructorScope`, `SignalScope` and `TypeAliasScope`.

Common to declarations:

| Method | Effect |
| --- | --- |
| `Doc(text)` | Documentation comment above the declaration |
| `Annotate(name, args...)` | Attribute, decorator or annotation |
| `Static()`, `Abstract()` | Modifiers every language accepts |
| `Public()`, `Private()`, `Protected()`, `Internal()` | Visibility (C# and TypeScript) |
| `Sealed()`, `Virtual()`, `Override()`, `Readonly()`, `Const()`, `Export()`, `AsyncModifier()` | Offered only where the language has the modifier |

`Parameter(name, type, defaultValue)` and `Returns(type)` take either a `CodeType` or a plain type name string. `Property` supports `GetOnly()`, `Getter(...)` and `Setter(...)` with a body.

## Languages

Three languages ship in `Auxil.CodeGeneration.Common.Languages`. Each language is a struct that lists the features it supports, and the builder only offers the matching methods.

| Language | Notable features |
| --- | --- |
| `CSharp` | Namespaces, usings, interfaces, generics with `where` constraints, constructors, try/catch, `do`/`while`, `for`, `match`, inner classes, the full modifier set |
| `TypeScript` | Imports, interfaces, top-level functions, generics, type aliases, object literals, `Export()`, async, nested functions |
| `GDScript` | `ClassName` and `Extends` on the file, signals, constructors, inner classes, `match`, `Const()` |

Asking for a feature a language lacks does not compile. `Namespace` is not available on `CodeBuilder<TypeScript>`, and `Signal` is only available for GDScript. The same fluent shape produces different syntax per language:

```csharp
CodeBuilder<TypeScript> ts = new();
ts.File("user.ts")
    .Import("./types", null, "Id")
    .Interface("User")
    .Property("id", "Id").EndProperty()
    .Property("email", CodeTypes.String).EndProperty()
    .Method("greet").Returns(CodeTypes.String).EndMethod()
    .EndInterface()
    .Function("makeUser")
    .Export()
    .Parameter("email", CodeTypes.String)
    .Returns("User")
    .Body(b => b.Return("{ id: 1, email, greet: () => email }"))
    .EndFunction()
    .EndFile();
```

```typescript
import { Id } from "./types";

interface User {
    id: Id;
    email: string;

    greet(): string;
}

export function makeUser(email: string): User {
    return { id: 1, email, greet: () => email };
}
```

GDScript has its own idiom: a file is a class, and signals and annotations are first-class.

```csharp
CodeBuilder<GDScript> gd = new();
gd.File("counter.gd")
    .Doc("A counter.")
    .ClassName("Counter")
    .Extends("Node")
    .Field("count", CodeTypes.Int, "0").Annotate("export").EndField()
    .Signal("changed").Parameter("value", CodeTypes.Int).EndSignal()
    .Method("increment")
    .Returns(CodeTypes.Bool)
    .Body(b => b.Line("count += 1").Line("changed.emit(count)").Return("count < 10"))
    .EndMethod()
    .EndFile();
```

```gdscript
## A counter.
class_name Counter
extends Node

@export
var count: int = 0

signal changed(value: int)

func increment() -> bool:
    count += 1
    changed.emit(count)
    return count < 10
```

If a model holds something a language cannot express, rendering skips it and adds a message to `Warnings` (for example "Interfaces are not supported in GDScript; skipped."). `Warnings` is cleared and refilled on every `Render()`.

```csharp
CodeBuilder<GDScript> w = new();
w.File("w.gd").EndFile();
if (w.Model is { } model)
{
    model.Children.Add(new CodeInterface { Name = "I" });
}
w.Render();
string.Join("|", w.Warnings); // "Interfaces are not supported in GDScript; skipped."
```

## Types

`CodeTypes` holds the canonical built-in types: `String`, `Int`, `Float`, `Double`, `Bool`, `Void`, `Object`, `Array`, `Dictionary`, `Null` and `Dynamic`. Each language maps them to its own names, so `CodeTypes.String` becomes `string` in C# and TypeScript and `String` in GDScript. Any other name passes through unchanged, so `"List<T>"` or `"Node"` can be used directly. `CodeType.Of("Name")` creates a type from a string, and every method that takes a `CodeType` also has an overload taking a `string`.

## Bodies

`Body(...)` takes either a string or a lambda over a `BodyBuilder<TLanguage>`. The body builder writes statements: `Line`, `Lines`, `Comment`, `BlankLine`, `Var`, `Const`, `Return`, `If`/`ElseIf`/`Else`, `ForEach`, `While`, `Break` and `Continue`. Languages that have them add `Throw`, `Try`/`Catch`/`Finally`, `For`, `DoWhile`, `Match` and nested functions. The condition and expression arguments are raw text in the target language.

## Editing statements by id

`Line`, `Return`, `Throw`, `Break` and `Continue` accept an optional `id`. After `EndFile()` you can change the model through the builder with `InsertBefore`, `ReplaceStatement` and `Remove`. An unknown id throws `CodeBuilderException`.

```csharp
CodeBuilder<CSharp> ed = new();
ed.File("e.cs").Class("E").Method("M")
    .Body(b => b.Line("Old();", "step").Line("Done();", "gone"))
    .EndMethod().EndClass().EndFile();
ed.InsertBefore("step", b => b.Line("First();"));
ed.ReplaceStatement("step", b => b.Line("New();"));
ed.Remove("gone");
ed.Render();
```

<!-- output -->
```csharp
class E
{
    void M()
    {
        First();
        New();
    }
}
```

Replacing a statement removes its id, so insert before it first.

## Options

`CodeBuilderOptions` sets the formatting and is passed to the `CodeBuilder` constructor.

| Option | Default | Meaning |
| --- | --- | --- |
| `Indent` | four spaces | Text for one indentation level |
| `LineEnding` | `"\n"` | Written after every line |
| `Semicolons` | `null` | `true` always, `false` never, `null` the language default |
| `BraceStyle` | `Allman` | `KAndR` puts `} else {` on one line (brace languages only) |

```csharp
CodeBuilderOptions options = new() { Indent = "\t", LineEnding = "\r\n", BraceStyle = BraceStyle.KAndR };
CodeBuilder<CSharp> k = new(options);
k.File("a.cs").Class("A").Method("M")
    .Body(b => b.If("x", i => i.Line("y();")).Else(e => e.Line("z();")))
    .EndMethod().EndClass().EndFile();
```

With tabs shown as `<tab>` and line endings as `\r\n`, the result is:

```text
class A {\r\n
<tab>void M() {\r\n
<tab><tab>if (x) {\r\n
<tab><tab><tab>y();\r\n
<tab><tab>} else {\r\n
<tab><tab><tab>z();\r\n
<tab><tab>}\r\n
<tab>}\r\n
}\r\n
```

## Writing files

The builder only produces text. It has no file API, so write the result yourself. The file name given to `File()` is stored in the model and is not used to write anything.

```csharp
string outputDirectory = Path.GetTempPath();
File.WriteAllText(Path.Combine(outputDirectory, "OrderRepository.cs"), code.Render());
```
