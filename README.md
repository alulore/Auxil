# Auxil

Auxil is a .NET utility library for shared application code. It collects the
small pieces that are useful across projects, including extension methods,
common result and version types, text and JSON helpers, process execution,
file watching, code generation, and grid pathfinding.

The library targets .NET 11. Its API is made up of ordinary
types and extension members, so projects can use the parts they need without
adopting a framework or a particular application structure.

## Example

```csharp
using Auxil.Extensions;

string title = "hello world".ToPascalCase();
int wordCount = "hello world".CountWords();

## Installation

Auxil is published on [nuget.org](https://www.nuget.org/packages/Auxil), so it
restores like any other package. No extra feed or token is needed:

```powershell
dotnet add package Auxil
```

## Development

Restore, build, and run the test suite with:

```bash
dotnet test Auxil.sln
```

## License

[MIT License](https://github.com/alulore/Auxil/blob/production/LICENSE)
