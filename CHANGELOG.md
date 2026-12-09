# Changelog

All notable changes to Auxil are documented here.

## Unreleased

### Breaking changes

- `ListExtensions.RandomItem()` is removed. Use `dice.Pick(list)` from `Auxil.Randomness` instead.

### Changed

- `Dummy` methods take an optional last `Dice? dice` parameter, so a seeded dice gives the same dummy text every time. Without one, each call rolls a fresh unseeded dice.

### Added

- `Auxil.Language`: CLDR 49 language basics for English, French, German, Russian, Greek, Japanese, Korean and Chinese, from `Languages.English`, `Languages.Get("en-GB")` and so on. Every language has plural categories for counts and ordinals (`PluralOf`, `OrdinalPluralOf`, decimals count as written), list joining (`JoinList` with And, Or and Unit styles), numbers in words (`NumberInWords(21)` is "twenty-one", with named rule sets such as `spellout-cardinal-feminine`), ordinals (`OrdinalInWords`, `OrdinalNumber`: "21st") and culture-correct `Capitalize`. The code comes from `data/cldr` through `dotnet run tools/language/generate.cs`, and a test fails when the generated files are stale.
- `Auxil.Procedural`: seeded noise that gives the same values on every platform. `Noise` has 1D gradient and 2D/3D simplex noise, layered, ridged and turbulence variants, domain warp, looping and tiling noise, and `Fill` for whole map chunks. `Cells` gives Worley/Voronoi regions with a stable id, and `Scatter.Points` spaces points out with Poisson disc sampling.
- `ShuffleBag<T>`, `BagSet<TKey, T>`, `DrawPile<T>` and `FairChance` in `Auxil.Randomness`: draws without repeats (alone or keyed), a pile with counts and card moves, and a chance that rises after each miss. Types that take a `Dice` do not save it, so save your dice too.
- `Seed.Fresh()` makes an unpredictable seed to start a new world.
- `Auxil.Randomness`: deterministic seeded randomness that gives the same numbers on every platform. A `Seed` can be keyed with `At(...)` so each thing gets its own repeatable rolls, and a `Dice` rolls ranges, chances, bell curves, picks, weighted picks and shuffles, and can be saved and loaded.

## 0.4.0 - 2026-12-07

### Breaking changes

- All public constants are now `SCREAMING_SNAKE_CASE`.
- `RegexLibrary`: `AbsoluteEndOfString` → `ABSOLUTE_END_OF_STRING`, `AnyCharacter` → `ANY_CHARACTER`, `AnyDigit` → `ANY_DIGIT`, `AnyLetter` → `ANY_LETTER`, `AnyLowerLetter` → `ANY_LOWER_LETTER`, `AnyNonDigit` → `ANY_NON_DIGIT`, `AnyNonLetter` → `ANY_NON_LETTER`, `AnyNonLowerLetter` → `ANY_NON_LOWER_LETTER`, `AnyNonUpperLetter` → `ANY_NON_UPPER_LETTER`, `AnyNonWhiteSpace` → `ANY_NON_WHITE_SPACE`, `AnyNonWord` → `ANY_NON_WORD`, `AnyUpperLetter` → `ANY_UPPER_LETTER`, `AnyWhiteSpace` → `ANY_WHITE_SPACE`, `AnyWord` → `ANY_WORD`, `Boundary` → `BOUNDARY`, `DottedAbbreviation` → `DOTTED_ABBREVIATION`, `EndOfString` → `END_OF_STRING`, `Float` → `FLOAT`, `HexColor` → `HEX_COLOR`, `HexDigit` → `HEX_DIGIT`, `Identifier` → `IDENTIFIER`, `Integer` → `INTEGER`, `LineBreak` → `LINE_BREAK`, `NonBoundary` → `NON_BOUNDARY`, `OneOrMore` → `ONE_OR_MORE`, `Punctuation` → `PUNCTUATION`, `SpaceOrTab` → `SPACE_OR_TAB`, `StartOfString` → `START_OF_STRING`, `Tab` → `TAB`, `UnsignedInteger` → `UNSIGNED_INTEGER`, `WhiteSpace` → `WHITE_SPACE`, `WithinDoubleQuotes` → `WITHIN_DOUBLE_QUOTES`, `WithinSingleQuotes` → `WITHIN_SINGLE_QUOTES`, `ZeroOrMore` → `ZERO_OR_MORE`, `ZeroOrOne` → `ZERO_OR_ONE`.
- `Grid`: `Blocked` → `BLOCKED`, `Open` → `OPEN`, `Ramp` → `RAMP`, `InPlaneDirectionCount` → `IN_PLANE_DIRECTION_COUNT`, `DirectionCount` → `DIRECTION_COUNT`.
- These public classes and records are now `sealed`: `BodyBuilder<TLanguage>`, `CodeBuilder<TLanguage>`, `FunctionStatementBuilder<TLanguage>`, `MatchBuilder<TLanguage>`, `ObjectLiteralBuilder<TLanguage>`, `CodeBuilderOptions`, `CodeWriter`, `CliCommand`, `Tags<T>`, `ContextualStringSplitOptions`, `FuzzySearch`, `FuzzySearchOptions`, `IsBetweenSearchOptions`, `RegexBuilder` and `TextOptions`.

### Changed

- Extension methods now live in C# 14 extension blocks. Call sites are unchanged.
- The code follows the alulore style (tabs, expression-bodied methods, auto-properties).

## 0.3.1 - 2026-12-07

### Changed

- Auxil is now on nuget.org instead of GitHub Packages, so restoring it no longer needs a GitHub token or an extra package source. Pushes to `production` no longer publish temporary CI packages.
- Dependencies: FastCloner 3.5.6 and Nager.Country 4.8.0.

### Fixed

- `CliCommand` no longer fails on Linux when a fast child process exits before its start time is read.

## 0.3.0 - 2026-11-22

### Breaking changes

- `FunctionStatementBuilder<TLanguage>.Async()` is now `AsyncModifier()`.
- The `DeclarationScope` extension `Async()` is now `AsyncModifier()`.
- `Auxil.Common.Cli.Cli` is now `CliCommand`.
- `Auxil.CodeGeneration.Common.Syntax.Shapes.Shapes` is now `SyntaxShapes`; the `Shapes` members on `ILanguage`, `LanguageProfile`, `RenderContext` and `ShapeContext` keep their names and now have the type `SyntaxShapes`.
- `CliCommand.OutputReceived` and `CliCommand.ErrorOutputReceived` are now `EventHandler<CliOutputEventArgs>` (was `EventHandler<string>`); read the line from `CliOutputEventArgs.Line`.
- `CliCommand.ExecuteAsync(CancellationToken, TimeSpan?)` is now `ExecuteAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default)`.

## 0.2.0 - 2026-11-21

### Changed

- The repository moved to `alulore/Auxil`, and packages are published to the alulore GitHub Packages feed.

### Added

- Pathfinding: grid path finding under `Auxil.Pathfinding` — 2D maps and stacked maps, a
  general-purpose A* with terrain costs, bitboard A*, JPS, JPS+, HPA*, flow fields for crowds,
  route smoothing, nearest-target search, incremental search, and a worker pool.

## 0.1.0 - Initial standalone release

This is the first standalone release of Auxil. The project, package, and
public namespaces use the `Auxil` name and target .NET 10 with C# 14.
