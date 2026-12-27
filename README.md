![Auxil](https://raw.githubusercontent.com/alulore/Auxil/production/assets/png/auxil-128.png)

# Auxil

**A general-purpose library for .NET 11: seeded randomness, grammar-aware text, JSON data files, pathfinding and everyday extensions.**

[![NuGet](https://img.shields.io/nuget/v/Auxil.svg)](https://www.nuget.org/packages/Auxil)
[![.NET 11](https://img.shields.io/badge/.NET-11-512BD4.svg)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/alulore/Auxil/blob/production/LICENSE)

Auxil covers the pieces most applications end up writing for themselves. Random numbers repeat exactly from a seed. Text is counted and cut the way a reader sees it. Sentences follow the grammar of the language they are written in. Data files report their mistakes with the file, line and column. You can use one namespace or all of them.

## Principles

- **Deterministic.** Seeded randomness, hashing, noise and maths give the same results on every machine, operating system and runtime.
- **Errors you can act on.** Messages give the location of a mistake and a "did you mean" suggestion. The data loader reports the problems in every file in one pass.
- **Correct with real text.** Strings are measured in grapheme clusters, parsing uses the invariant culture, and grammar comes from Unicode CLDR data.
- **No framework.** Plain types and extension members, with nothing to register or configure.

## Installation

```powershell
dotnet add package Auxil
```

Auxil targets .NET 11 and is published on [nuget.org](https://www.nuget.org/packages/Auxil).

## What's inside

| Area | What it gives you |
| --- | --- |
| [Randomness](https://github.com/alulore/Auxil/blob/production/docs/randomness.md) | Seeded dice, shuffle bags and stable hashes, identical on every platform. |
| [Maths](https://github.com/alulore/Auxil/blob/production/docs/maths.md) | Curves, easing, fades and bit-identical trigonometry, exponentials, logarithms and powers. |
| [Procedural](https://github.com/alulore/Auxil/blob/production/docs/procedural.md) | Seeded simplex noise, Voronoi regions and Poisson-disc point scattering. |
| [Collections](https://github.com/alulore/Auxil/blob/production/docs/collections.md) | Recent lists, cooldowns, charges, meters, layered values and timelines on a time you count up yourself, graphs and tag queries. |
| [Data](https://github.com/alulore/Auxil/blob/production/docs/data.md) | Typed ids and JSON data files with precise, located error messages. |
| [Templates](https://github.com/alulore/Auxil/blob/production/docs/templates.md) | Text templates with grammar, variants and conditions, checked when they are loaded. |
| [Conditions](https://github.com/alulore/Auxil/blob/production/docs/conditions.md) | Rules written as text, checked against a schema, with clear errors and suggestions. |
| [Formulas](https://github.com/alulore/Auxil/blob/production/docs/formulas.md) | Calculations written as text, such as `10 + level * 2`, checked when they are loaded. |
| [Language](https://github.com/alulore/Auxil/blob/production/docs/language.md) | Grammar, plurals, number spelling and word counting for eight languages, built on CLDR. |
| [Text](https://github.com/alulore/Auxil/blob/production/docs/text.md) | Grapheme-aware string cutting, case conversion, parsing, fuzzy search and a fluent regex builder. |
| [Extensions](https://github.com/alulore/Auxil/blob/production/docs/extensions.md) | Helpers for lists, arrays, dictionaries, enums, dates, XML and deep cloning. |
| [JSON](https://github.com/alulore/Auxil/blob/production/docs/json.md) | Serialisation helpers, single-or-list reading and dot-path reads on JSON nodes. |
| [Saves](https://github.com/alulore/Auxil/blob/production/docs/saves.md) | Saves that load after an update, and files that survive a crash while writing. |
| [Files](https://github.com/alulore/Auxil/blob/production/docs/files.md) | Directory copying and a debounced file watcher with batched change events. |
| [Processes](https://github.com/alulore/Auxil/blob/production/docs/cli.md) | A fluent process runner with captured output, exit codes, streaming, timeouts and cancellation. |
| [Notifications](https://github.com/alulore/Auxil/blob/production/docs/notifications.md) | An in-memory notification centre with read, dismiss, archive, expiry and change events. |
| [Grids](https://github.com/alulore/Auxil/blob/production/docs/grids.md) | Tiles that hold anything, with lines, circles, connected areas, line of sight and fitting. |
| [Pathfinding](https://github.com/alulore/Auxil/blob/production/docs/pathfinding.md) | Grid pathfinding with five algorithms, multi-floor maps, an async pool and crowd flow fields. |
| [Code generation](https://github.com/alulore/Auxil/blob/production/docs/code-generation.md) | Fluent, type-safe builders that write C#, TypeScript and GDScript source files. |
| [Core types](https://github.com/alulore/Auxil/blob/production/docs/core-types.md) | Result types, all-or-nothing changes, semantic version numbers, string enum values and seeded dummy text. |

### Offline, for the version you have

The guides above and the changelog are also in the package, so people and coding agents can read them offline, and they match the installed version. NuGet unpacks them in its package folder and copies nothing into your project:

```text
~/.nuget/packages/auxil/<version>/docs/randomness.md
~/.nuget/packages/auxil/<version>/CHANGELOG.md
```

On Windows the folder is `%USERPROFILE%\.nuget\packages`. If yours is somewhere else, `dotnet nuget locals global-packages --list` shows where. Each guide has the same file name as its link in the table.

## A closer look

### Data files that explain their mistakes

`Registry<T>` loads a folder of hand-written JSON definitions. It reports the problems in every file in one pass, each with its file, line and column, so you can fix a folder without reloading after each mistake. Here `Product` is a plain class with `Id`, `Name` and `Stock` properties.

```csharp
using Auxil.Data;

RegistryLoadResult<Product> loaded = Registry<Product>.Load("data/broken");
Console.WriteLine(loaded);
```

```text
id 'Bolt' must be lower case, such as 'bolt' in data/broken/bad.json:2:9
duplicate product id 'widget' in data/broken/bad2.json:1:41. First defined in data/broken/bad2.json:1:3.
expected an object, found a number in data/broken/bad2.json:1:78
invalid JSON: Expected start of a property name or value, but instead reached end of data in data/broken/syntax.json:2:1
'stock' must be a whole number, but got "ten" in data/broken/type.json:3:12
unknown property 'nam' in product in data/broken/typo.json:1:17. Did you mean 'name'?
```

### Sentences with the right grammar

Templates handle counts, verb agreement, pronouns and articles. Mistakes in a template are reported when it is loaded, not when a user first sees it.

```csharp
using Auxil.Language;
using Auxil.Templates;

TemplateSchema schema = new TemplateSchema().Person("user").Number("count", 0);
TemplateLibrary library = new(schema);
library.Add("ready", "{count.count_in_words(\"file\")} {count.verb(\"be\")} ready for {user}.");
library.Validate();

TemplateValues values = new TemplateValues(schema)
    .Person("user", "Sam", Languages.English.Pronouns.They).Set("count", 3);
library.Get("ready").Render(values);    // "Three files are ready for Sam."
values.Set("count", 1);
library.Get("ready").Render(values);    // "One file is ready for Sam."

Noun city = new("Stadt", Gender.Feminine, Plural: "Städte");
Languages.German.WithArticle(city);                                              // "die Stadt"
Languages.German.Possessive(Languages.German.Pronouns.She, city, plural: true);  // "ihre Städte"
```

### Randomness you can replay

A seed gives the same rolls on every machine, so generated content, test data and previews can be rebuilt from one number.

```csharp
using Auxil.Randomness;

Seed seed = Seed.From("level-3").At("user-42");
Dice dice = seed.Dice();
dice.Range(1, 7);                    // 5, everywhere
dice.Bell(170.0, 8.0);               // 171.5246997307986, a bell curve around 170
ShuffleBag<string> tips = new(["Save often", "Try the search", "Press ? for help"], dice);
tips.Next();                         // "Press ? for help", no repeats until all are used
StableHash.ToShortId(StableHash.Of(seed.Value, "invite"));   // "a5c5q3"
```

### Text measured the way people read it

Lengths and cuts work in grapheme clusters, so an emoji or an accented letter is never split. Parsing does not depend on the machine's culture.

```csharp
using Auxil.Extensions;
using Auxil.Language;

"a🙂b".Length;                         // 4
"a🙂b".CountCharacters();              // 3
"🙂🙂abc".Left(1);                     // "🙂"
"XMLHttpRequest".ToCamelCase();        // "xmlHttpRequest"
"1.5".Parse<double>();                 // 1.5, on every machine
Languages.English.CountSentences("Mr. Smith went home. He slept.");   // 2
```

## Status

Auxil is used across a number of projects and shared under the MIT licence. You are welcome to use it in your own work. The source is public for reference, and the project does not take issues or pull requests.

Auxil is not yet at 1.0, so a minor version can contain breaking changes. Every one is listed, with its replacement, in the [changelog](https://github.com/alulore/Auxil/blob/production/CHANGELOG.md).

## License

Auxil is released under the [MIT License](https://github.com/alulore/Auxil/blob/production/LICENSE).

Language data comes from the [Unicode CLDR](https://cldr.unicode.org) and the [Unicode Character Database](https://www.unicode.org/ucd/), under the Unicode License v3. See [third-party notices](https://github.com/alulore/Auxil/blob/production/THIRD-PARTY-NOTICES.md).
