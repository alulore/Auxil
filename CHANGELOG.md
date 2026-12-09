# Changelog

All notable changes to Auxil are documented here.

## Unreleased

### Breaking changes

- `ListExtensions.RandomItem()` is removed. Use `dice.Pick(list)` from `Auxil.Randomness` instead.
- `CharExtensions` keeps only `Repeat`. The one-line wrappers are removed; call the `char` methods instead: `IsLower()` → `char.IsLower(c)`, `IsUpper()` → `char.IsUpper(c)`, `IsDigit()` → `char.IsDigit(c)`, `IsControlChar()` → `char.IsControl(c)`, `IsWhiteSpace()` → `char.IsWhiteSpace(c)`, `IsLetter()` → `char.IsLetter(c)`, `IsLetterOrDigit()` → `char.IsLetterOrDigit(c)`, `ToLowerInvariant()` → `char.ToLowerInvariant(c)`, `ToUpperInvariant()` → `char.ToUpperInvariant(c)`.
- `string.Lines` is removed. Use `text.GetLines()`, which has the same result and also takes `removeEmptyLines: false`.
- `StringBuilder.AppendWithNewLine(NewLineCharacter)` (newline only) is removed. Use `NewLine(NewLineCharacter)`. `AppendWithNewLine(string?, NewLineCharacter)` stays.
- `Parse<T>()` and `TryParse<T>()` on strings now use `CultureInfo.InvariantCulture` instead of the current culture, so `"1.5"` is 1.5 on every machine. Both take an optional `IFormatProvider? provider = null` for a specific culture.
- `ToCamelCase()`, `ToPascalCase()` and `ToSnakeCase()` split words differently. Any character that is not a letter or digit is a separator (tabs, line breaks, `.`, `,`, `/` and so on), a word also ends before a capital after a lowercase letter, at the end of an acronym, and between letters and digits. `"HelloWorld"` is now `helloWorld` (was `helloworld`), `"XMLHttpRequest"` is `XmlHttpRequest` (was `Xmlhttprequest`), `"helloWorldABC"` is `helloWorldAbc` (was `helloworldAbc`) and `"TITLE".ToSnakeCase()` is `title` (was `TITLE`). Text without letters or digits gives `""` instead of throwing.
- `RemoveSuffix()` only removes a suffix the text ends with. `"foo.txt.bak".RemoveSuffix(".txt")` is now `foo.txt.bak` (was `foo`).
- `AllIndexesOf("")` throws `ArgumentException` (it threw an unclear error before).
- `Left()`, `Right()` and `CountCharacters()` count grapheme clusters (what a reader sees as one character) instead of UTF-16 units: `"🙂🙂".Left(1)` is `🙂`, `"é".CountCharacters()` is 1, and `\r\n` is one character.
- `RemoveLeft()`, `RemoveRight()` and `StringBuilder.RemoveLast()` also count grapheme clusters, so they never leave half an emoji or a loose combining mark. With `treatNewLineAsSingle: false` a CRLF pair still counts as two.
- `FuzzySearch` compares word starts and ends and sizes its max score in grapheme clusters, so scores match the grapheme-based common subsequence length.
- Reading a string as a number in `JsonExtensions.Get<T>()` (`int`, `double`) uses `CultureInfo.InvariantCulture`, so `"1.5"` is 1.5 under tr-TR.
- `LongestCommonSubsequence()` compares grapheme clusters, so it no longer returns half an emoji.
- `IsAllUpper` and `IsAllLower` are `false` when the text has no cased letter (`"123"`, `""`, `"   "`). `IsAlphanumeric()` is `false` for the empty text.
- `EndLineCount()` also counts a lone `\r`.
- `CountParagraphs()` treats lines that hold only white space as blank, returns 0 for white space, and handles mixed `\n`, `\r\n` and `\r`.
- The string word and sentence counters are removed, because they got common text wrong (`"Mr. Smith went home."` was 2 sentences, `"a - b"` 3 words, `"well—maybe"` 1 word and `"rock-n-roll ' -"` 3 unique words). Use the language, which splits by Unicode UAX #29 and its CLDR abbreviations: `text.CountWords()` → `Languages.English.CountWords(text)`, `text.Words` → `Languages.English.Words(text)` (now a read-only list, with `'tis` as `tis`, "‘curly’" as `curly` and "well-known" as one word), `text.CountSentences()` → `Languages.English.CountSentences(text)`, `text.CountUniqueWords()` → `Languages.English.CountUniqueWords(text)` and `text.GetWordFrequency()` → `Languages.English.WordFrequency(text)` (a read-only dictionary with keys lower-cased by the language's culture). The options have no replacement: words and sentences are always counted by the language's rules, hyphenated words are one word, numbers are words, and counting is always case-insensitive (lower the case yourself for a case-sensitive count: `Words(text)`).
- `TextOptions` only keeps `ExcludeEndLineCharacters` and `CharactersToExclude`, which `CountCharacters()` uses. `CountCaseSensitiveWords`, `CountHyphenatedWordAsSingle`, `CountNumbers` and `ExcludeLowerCharacterAfterSentenceEnd` are removed with the counters.
- `PathMap.SetExtraCost` and `PathMapStack.SetExtraCost` accept 0 to `PathMap.MAX_EXTRA_COST` (10,000). Larger costs could overflow the route cost (`int.MaxValue` turned the route cost negative) or make the search allocate a bucket per cost value. Use `SetBlocked` for tiles that cannot be crossed.

### Fixed

- `CapitalizeSentences` matches the language's abbreviations without regard to case, so `then mr. smith left.` becomes `Then mr. smith left.` (`smith` stays lower case). A single lower-case letter and a few English abbreviations that are ordinary words when lower case (`ad.`, `rep.`, `min.` and so on) still end a sentence. Sentence splitting (`Sentences`, `CountSentences`) is unchanged.
- `IsBetween` is `false` when the text is already closed by the right delimiter or the left one is closed before it: `"(x) abc (y)".IsBetween("abc", '(', ')')`. Nested pairs work, and an escape character that is itself escaped (`\\(`) no longer escapes the delimiter.
- `GetTextInQuotes()` no longer treats an apostrophe inside a word as a quote (`"It's 'here'"` gives `here`) and understands curly quotes “ ” and ‘ ’.
- `StringBuilder.RemoveLast()` only counts `\r\n` pairs inside the part it removes, and gives the same result as `RemoveRight()`.
- `Capitalize()` uses title case for the first letter (`ǆ` becomes `ǅ`) and keeps combining marks.
- `RemoveDiacritics()` also maps Ø/ø, Ł/ł, Đ/đ to O/o, L/l, D/d, and Æ/æ, Œ/œ to AE/ae, OE/oe. `ß` stays.
- `RemoveConsecutiveDuplicates()` runs in one pass instead of a regex per character.
- `FuzzySearch` is about twice as fast on short words and no longer matches different emoji that share a surrogate.
- `JumpPointSearch` and `JpsPlus` with `Options.Smooth = false` returned only the cells where the route turns, so consecutive points could be far apart. Every algorithm now lists every tile of the route when smoothing is off (smoothing then runs over the full route, so waypoints are as good as with the other algorithms).
- `HpaStar` could return a route that cost more than the cheapest one when start and goal share a cluster: it took the best route inside the cluster even when leaving it and coming back was cheaper, and it lost the goal-side costs when the start search reused the same buffers. It is now optimal on every map. Maps with more than 24 million entrance pairs used a table cut down to each entrance's nearest 12 partners, which could report `NoPath` for a route that exists; those maps now compute the costs per query instead (same routes, slower queries).
- `PathMapStack`: blocking and then unblocking a stair tile turned it into plain ground and disconnected the layers. A stair now stays a stair.
- `PathMapStack`: stairs on layers 0-1 and 2-3 at the same tile also connected layers 1 and 2 (any two stair tiles on neighbouring layers counted as linked). A stair now joins exactly the two layers it was connected between.
- `PathMap.HasTerrainCosts` and `PathMapStack.HasTerrainCosts` stayed true after every extra cost was set back to 0, so `BitboardAStar`, `JumpPointSearch`, `JpsPlus` and `HpaStar` still refused the map. They are false again once no tile has a cost.
- A `PathSearch` whose `Pathfinder` ran another query reported that query's status and cost, or crashed rebuilding the route from overwritten buffers. `Step` and `GetResult` now throw `InvalidOperationException` for a search that another `TryFindPath` or `BeginSearch` on the same finder abandoned.
- `PathfinderPool.FindPathAsync` kept its concurrency slot forever when creating the worker threw (for example `JumpPointSearch` on a map with terrain costs), so the next query with `maxConcurrency: 1` waited forever. Queries still waiting for a slot when the pool is disposed also waited forever; they now throw `ObjectDisposedException`.
- `new PathMap(65537, 65537)` wrapped the tile count to 131073 and handed out a map that read out of range. A map or stack with more tiles than an array can hold is rejected with `ArgumentOutOfRangeException`.
- Smoothing a long winding route took time quadratic in the route length (62 ms for a 3,000-tile maze route, 80 times the search itself). A cheapest route can only be shortcut along its straight-run prefix, so the finder now tries just those candidates: the same waypoints in about 1 ms.

### Changed

- Routes from `JumpPointSearch` and `JpsPlus` with `Options.Smooth = false` now list every tile (see Fixed), so `PathResult.Points` is longer for those two algorithms than before.
- `Dummy` methods take an optional last `Dice? dice` parameter, so a seeded dice gives the same dummy text every time. Without one, each call rolls a fresh unseeded dice.

### Added

- `Auxil.Templates`: templates get grammar from `Auxil.Language`. `new TemplateSchema(language)` (English by default; `"language": "fr"` in JSON) sets the language every template parsed with it is checked for. `.Person("target")` declares a person slot, set with `values.Person("target", "Maren", Languages.English.Pronouns.She)`: `{target}` and `{target.name}`, `subject`, `object`, `possessive`, `possessive_alone`, `reflexive`, `is`, `was`, `has`, plus English `{target.owner}` ("Maren's") and `{target.verb("look")}` ("looks" or "look" with the pronoun). Text slots get English `with_article`, `plural`, `plural(count)`, `owner`, `title_case` and `verb("look")`; number slots get `in_words`, `ordinal` and `ordinal_in_words` in every language and English `roughly`, `count("wolf")`, `count_in_words("wolf")`, `time_ago`, `time_from_now` and `verb("look")`. A member on the wrong kind of slot is the new error T040 and an English-only member in another language is T041, both listing the valid members; unknown names get a "did you mean". Person slots work in `TemplateCheck` (not set, she, he, they), conditions reject them, and `tools/templates` has a person slot and grammar in its sample. The grammar names are built in like `cap`, so a transform or a text property cannot use them as a name.
- `Auxil.Templates`, in every language: person slots take `PronounForms` (`values.Person("hero", "Maren", Languages.French.Pronouns.She)`) in a schema that is not English, and `PronounSet` in an English one. `name`, `subject`, `object` and `reflexive` work everywhere; `possessive` and `possessive_alone` are a parse error (new code T042) in a language where no pronoun set has one fixed word (French and German `possessive`, French, German and Greek `possessive_alone`) and empty for a single set that lacks it; `is`, `was` and `has` are English-only. Korean templates get the particles `topic`, `as_subject`, `as_object`, `and`, `with`, `direction`, `or` and `and_informal` on text, one-of and person slots. T041 now says which language a member belongs to. One-of slots get the text grammar directly (`{tie.with_article}`), and number slots get `roughly("wolf")` ("a few wolves"). `TemplateTidy.CapitalizeFirst` is now `CapitalizeSentences`: it capitalises every sentence with the schema language's `CapitalizeSentences` (so `.cap` is not needed after a full stop, "Mr." does not end a sentence, and languages without case are unchanged).
- `Auxil.Collections`: `Charges` is "N uses, and one comes back every `rechargeTime`": `Available(now)`, `TryUse(now)` and `TryUse(now, count)`, `NextChargeIn(now)` and `Refill(now)`. Recharging is worked out from the times you pass, with no ticking, and using a charge while not full does not reset the wait for the next one. Time going backwards past the last use throws. Save and load with `ToState()` and `Charges.FromState(state)`.
- `Auxil.Collections`: `RecentList<T>` is a fixed-size, newest-first memory of items, such as the last lines an NPC said. `Add` moves an item already there to the newest place (no duplicates) and forgets the oldest when full; `AgeOf(item)` is 0 for the newest and -1 when absent; `Freshness(item)` is `1 − AgeOf / Capacity` (1 for the newest, 0 when absent) to feed a `ScoreCurve`; `Remove`, `Clear`, `Newest` and enumeration newest to oldest. Save and load with `ToState()` and `RecentList<T>.FromState(state)`. `ShuffleBag` keeps its own recent draws, because its saved state keeps repeats that a `RecentList` would merge.
- `Auxil.Collections`: `Cooldowns<TKey>` tracks "not again until" times you pass in (days, seconds, turns; it never reads a clock). `Start(key, now, duration)` restarts, `IsReady(key, now)` is true at the end time exactly, `Remaining(key, now)` is 0 when ready, `Clear(key)`, `ClearAll()` and `RemoveExpired(now)` to bound memory. Save and load with `ToState()` and `Cooldowns<TKey>.FromState(state)`.
- `StableHash` in `Auxil.Randomness` is the public face of the seed hashing: `Of("Maren")`, `Of(12)`, `Of(worldSeed, "Maren", "mood", day)` and `Combine(a, b)` give the same 64-bit hash on every run, machine and .NET version (unlike `string.GetHashCode`; not cryptographic; order matters). It matches `Seed.From` and `Seed.At`. `ToUnit(hash)` is a number in [0, 1) from the top 53 bits, `Pick(items, hash)` or `Pick(items, "key")` picks an item without bias, and `ToShortId(hash, length)` is a short lower-case id (1 to 13 characters of `0-9a-z` without `i`, `l`, `o`, `u`; 6 characters is about 1.07 billion ids). The values are pinned by tests and by the TypeScript reference in `tools/randomness`.
- `Auxil.Maths`: curves and deterministic maths. `ExactMath` has `Exp`, `Exp2`, `Log`, `Log2`, `Pow`, `Sin`, `Cos`, `Tan`, `Atan`, `Atan2` and `Sqrt` that give the same bits on every machine (only `+ - * /`, `Math.Floor` and `Math.Sqrt` are used, never fused multiply-add), accurate to about 1 ulp against `Math.*` over a million random samples each, with a TypeScript cross-check in `tools/maths`. `Curves` has `InverseLerp`, `Remap`, `RemapClamped`, `SmoothStep` and `SmootherStep`. `Ease` has `Linear` and `In`/`Out`/`InOut` for Quad, Cubic, Quart, Quint, Sine, Expo, Circ, Back, Elastic and Bounce (exactly 0 at 0 and 1 at 1), plus `EaseKind` and `Ease.Apply` so data can name an ease. `Fade` has `HalfLife`, `Toward`, `Linear` and `Factor`. `Curve` is a keyframe curve (linear, step, or smooth monotone cubic that never overshoots between points) with JSON. `ScoreCurve` turns a 0 to 1 situation value into a 0 to 1 utility score (linear, quadratic, logistic, step, inverse or a `Curve`) with JSON. `Smooth` has a critically damped `Damp` (double, `Vector2`, `Vector3`) and frame-rate independent `Toward`. Scalars are `double` only, like `System.Math`: a `float` overload would win for `Sin(1)` and lose precision.
- `Auxil.Language`: English grammar helpers on `Languages.English`. `WithArticle("hour")` is "an hour" (by sound: "an FBI agent", "a unicorn", "an 11"), `Plural("wolf")` is "wolves" (irregulars, f to ves, -o, compounds like "mothers-in-law", capitalization kept), `PluralFor`, `Count(3, "wolf")` is "3 wolves", `CountInWords` is "three wolves" ("no wolves" for 0), `Possessive` ("James's", "James'", "wolves'"), `TitleCase` ("The Lord of the Rings"), `Pronouns` (`She`, `They`, `Custom(...)` with `Is`, `Was`, `Has`), `Verb("go", Pronouns.She)` is "goes", `TimeAgo` / `TimeFromNow` ("yesterday", "three hours ago", "in a moment") and `Roughly(12, "wolf")` is "about a dozen wolves". The word lists live in `data/language/en` and are turned into code by `tools/language/generate.cs`.
- `Auxil.Language`: grammar extras for the non-English languages. The game supplies a noun's facts and Auxil does the grammar, with no noun dictionaries. `Noun` carries `Text`, `Gender` (`Gender.None`, `Masculine`, `Feminine`, `Neuter`), `Plural`, `Counter` and `NoElision`. `ILanguage.ByCount(count, PluralForms)` (also for `decimal`) picks a noun form by CLDR plural category, falling back to `Other`: Russian 1 "волк", 2 "волка", 5 "волков", 21 "волк". `Korean` particles `Topic` (은/는), `Subject` (이/가), `Object` (을/를), `And` and `With` (와/과), `Direction` (으로/로, ㄹ takes 로), `Or` (이나/나) and `AndInformal` (이랑/랑) choose by the final consonant ("마렌은", "서울로", "3은" because 3 is 삼) and give the combined form for a word that ends in a Latin letter ("Kim은(는)"). `French.WithArticle` (le, la, l', les, un, une, des, with `NoElision` for "le héros") and `German.WithArticle` (der, die, das, ein, eine; plural "die Wölfe" needs `Noun.Plural`), both nominative only. `Pronouns` on French, German, Russian, Greek, Japanese, Korean and Chinese holds `He`, `She`, `They`, `TheyFeminine`, `It` and (French "iel") `Neutral` as `PronounForms` (`Subject`, `Object`, `Possessive`, `PossessiveAlone`, `Reflexive`, `Gender`, `IsPlural`). `French.Possessive` and `German.Possessive` give "son loup", "sa maison", "son amie", "ses loups", "sein Wolf", "seine Katze", "ihr Haus". `Japanese.Count`/`CountInWords` give "3匹" and "三匹" with the counter of `Noun.Counter` (default つ for 1 to 9, 個 after), and `Chinese.Count`/`CountInWords` give "3只猫" and "两只猫" (两 for 2, 200 and 2000, "十二只猫" for 12), with 个 as the default counter.
- `Auxil.Language`: CLDR 49 language basics for English, French, German, Russian, Greek, Japanese, Korean and Chinese, from `Languages.English`, `Languages.Get("en-GB")` and so on. Every language has plural categories for counts and ordinals (`PluralOf`, `OrdinalPluralOf`, decimals count as written), list joining (`JoinList` with And, Or and Unit styles), numbers in words (`NumberInWords(21)` is "twenty-one", with named rule sets such as `spellout-cardinal-feminine`), ordinals (`OrdinalInWords`, `OrdinalNumber`: "21st") and culture-correct `Capitalize`. The code comes from `data/cldr` through `dotnet run tools/language/generate.cs`, and a test fails when the generated files are stale.
- Text segmentation on every `ILanguage`, by Unicode 17 UAX #29 (the generator turns the property files into compact lookup tables, and the official word and sentence test files, 1944 and 512 lines, all pass): `Words(text)` and `WordRanges(span)`, `Sentences(text)` and `SentenceRanges(span)` (ranges are allocation free), `CountWords`, `CountSentences`, `CountUniqueWords` and `WordFrequency`. Words keep apostrophes inside ("don't", "o'clock", also ’) and join letters across a hyphen ("well-known"); sentences honor the language's CLDR abbreviations ("Mr.", "z.B."; English also gets "Dr.", "Drs.", "e.g.", "i.e.", "cf.", "etc.", "p.m.", "approx.", "incl.", "misc." and "esp.", so a real sentence end after "etc." or "p.m." does not split, and ordinary words CLDR lists ("Go.", "Is.", "I.", "Ok.", German "Test.") are ignored) and a line break always ends a sentence. Chinese and Japanese split into characters (kana runs for katakana) until a dictionary exists.
- `CapitalizeSentences(text)` capitalizes the first letter of each sentence in one pass (`"hi," she said. "yes."` becomes `"Hi," she said. "Yes."`, `'tis` becomes `'Tis`, "Mr. smith" and "file.txt" stay), with the language's culture. `Shorten(text, maxLength, ellipsis)` cuts at a word boundary within a grapheme budget and never splits an emoji, flag or combining mark.
- `ContentWords(text)` and `Similarity(a, b)` (0 to 1) for finding lines that say the same thing: lower case, stop words removed, stemmed. English has 175 stop words and the Snowball "Porter2" stemmer (3.1.0 revision); the other languages only lower-case for now.
- `LongestCommonSubsequenceLength()` returns just the length, in memory proportional to the shorter text. `LongestCommonSubsequence()` now needs memory linear in the text instead of `n × m` (two 20,000-character texts used 1.6 GB before).
- `Auxil.Templates`: text templates that are checked when they load, not in game. Slots with properties and transforms (`{name.obj.cap}`), choices (`{Grand|Fine}`), optional parts (`[ and {name}]`), `{if}` conditions, `{>snippet}` inserts, a `TemplateLibrary` that reports every error with its line, column and a "did you mean" suggestion, and `TemplateCheck`, which renders every input combination and lints the output. Rendered text is tidied (spacing, punctuation, first letter) and choices can be rolled with a `Dice` or drawn from a `BagSet` without repeats. `dotnet run tools/templates/check.cs` checks a schema and template files from the command line.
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
