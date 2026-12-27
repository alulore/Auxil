# Core types

Small types that many programs end up writing themselves: a result that carries an error message instead of throwing, a group of changes that all happen or none do, a semantic version number, a log level, string values for enum members, and dummy text for filling screens and tests. They live in `Auxil.Common`, `Auxil.Attributes`, `Auxil.Utilities` and `Auxil.Utilities.DummyUtility`. Typed ids are covered in [Data](data.md).

## Result

`Result` is the outcome of an operation without a value. `Result<T>` carries a value on success. Both carry an error message on failure. They are classes with private constructors, so you create them with `Ok`, `Error` or `Catch`.

```csharp
using Auxil.Common;

Result ok = Result.Ok();
Result failed = Result.Error("File not found");
Console.WriteLine($"{ok.IsSuccess} {failed.IsFailure} {failed.ErrorMessage}");
// True True File not found
```

`Catch` runs a delegate and turns any exception into an error result carrying the exception's message.

```csharp
Result caught = Result.Catch(() => File.ReadAllText("missing-file.txt"));   // failure, message names the file

Result<int> parsed = Result<int>.Catch(() => int.Parse("42"));
Result<int> bad = Result<int>.Catch(() => int.Parse("abc"));
Console.WriteLine($"{parsed.Value} | {bad.ErrorMessage}");
// 42 | The input string 'abc' was not in a correct format.
```

`Result<T>` can be transformed without checking the state at each step. `Map` changes the value, `Bind` chains an operation that can fail itself, and `Match` turns the result into one value (or runs one of two actions). A failure passes through `Map` and `Bind` untouched.

```csharp
Result<string> label = parsed.Map(v => $"Order #{v}");
Console.WriteLine(label.Value);                 // Order #42

Result<int> doubled = parsed.Bind(v => v > 100 ? Result<int>.Ok(v * 2) : Result<int>.Error("Too small"));
Console.WriteLine(doubled.ErrorMessage);        // Too small

string text = bad.Match(v => $"got {v}", e => $"failed: {e}");
Console.WriteLine(text);                        // failed: The input string 'abc' was not in a correct format.

Console.WriteLine(bad.GetValueOrDefault(-1));   // -1
```

A result deconstructs into its state and value, and checking `IsSuccess` tells the compiler that `Value` is not null:

```csharp
(bool isSuccess, int value) = parsed;
Console.WriteLine($"{isSuccess} {value}");      // True 42

if (parsed.IsSuccess) { int definitely = parsed.Value; Console.WriteLine(definitely); }   // 42
```

`Error(null)` throws `ArgumentNullException`. On a failed `Result<T>`, `Value` is the default of `T`.

## Changes

Some things must happen together or not at all. In a trade, the gold goes one way and the sword the other; when the bag turns out to be full, both go back. `Changes` takes back everything you told it about, the newest first, unless you call `Keep`.

```csharp
int gold = 100;
List<string> shop = ["sword"];
List<string> bag = [];

bool Buy(string item, int price, int bagSize)
{
    using Changes trade = new();

    trade.Remember(gold, old => gold = old);
    gold -= price;

    trade.Do(() => shop.Remove(item), undo: () => shop.Add(item));

    if (gold < 0 || bag.Count >= bagSize)
    {
        return false;   // the gold and the sword go back
    }

    bag.Add(item);
    trade.Keep();

    return true;
}

Buy("sword", price: 50, bagSize: 0);   // False: gold is 100 and the sword is in the shop
Buy("sword", price: 50, bagSize: 1);   // True: gold is 50 and the sword is in the bag
```

- `Remember(value, restore)` keeps a value from before you change it. For a class you change inside, remember a copy or its `ToState()`.
- `Do(change, undo)` makes the change now and remembers how to take it back.
- Everything is taken back when something throws as well.
- To let several methods take part, pass them the same `Changes`.
- It only takes back what you told it about, and it does not work across threads.

## VersionNumber

`VersionNumber` is an immutable value (a `readonly record struct`) with `Major`, `Minor`, `Patch`, `Build` and a `Stage`. It parses and prints text such as `1.2.3-beta+5`, compares correctly, and can bump its parts.

```csharp
VersionNumber v1 = VersionNumber.Parse("1.2.3-beta+5", null);
Console.WriteLine($"{v1} {v1.Major} {v1.Minor} {v1.Patch} {v1.Build} {v1.Stage}");
// 1.2.3-beta+5 1 2 3 5 Beta

Console.WriteLine(new VersionNumber(2, 1));     // 2.1.0
```

The text form is `major[.minor[.patch]][-stage][+build]`. The stage is one of `pre`, `alpha`, `beta` or `rc`. Parts are plain unsigned whole numbers, and a missing minor or patch is 0. `TryParse` returns `false` for text it cannot read, and `Parse` throws `FormatException`. The `IFormatProvider` argument is not used, so pass `null`.

```csharp
VersionNumber.TryParse("1.x", null, out VersionNumber _);                       // False
VersionNumber.TryParse("1.2", null, out VersionNumber two);                     // True, two is 1.2.0
try { VersionNumber.Parse("one", null); } catch (FormatException e) { Console.WriteLine(e.Message); }
// "one" is not a valid version number.
```

Versions compare by major, minor and patch. A pre-release (`pre`, `alpha`, `beta`, `rc`) sorts before the release with the same numbers, and pre-release stages sort in that order. After that, the build number decides. Numbers compare as numbers, so `1.10.0` is greater than `1.9.0`.

```csharp
VersionNumber.Parse("1.2.3-rc", null) < VersionNumber.Parse("1.2.3", null);      // True
VersionNumber.Parse("1.2.3-beta", null) < VersionNumber.Parse("1.2.3-rc", null); // True
VersionNumber.Parse("1.10.0", null) > VersionNumber.Parse("1.9.0", null);        // True
VersionNumber.Parse("1.2.3+2", null) > VersionNumber.Parse("1.2.3+1", null);     // True

VersionNumber[] sorted = new[] { "1.10.0", "1.2.0", "1.2.0-alpha", "0.9.1" }
    .Select(x => VersionNumber.Parse(x, null)).Order().ToArray();
Console.WriteLine(string.Join(" < ", sorted));
// 0.9.1 < 1.2.0-alpha < 1.2.0 < 1.10.0
```

`BumpMajor`, `BumpMinor` and `BumpPatch` return a new version. A bump resets the lower parts, but keeps the stage and build.

```csharp
Console.WriteLine(new VersionNumber(1, 4, 7).BumpMinor());   // 1.5.0
Console.WriteLine(new VersionNumber(1, 4, 7).BumpMajor());   // 2.0.0
Console.WriteLine(new VersionNumber(1, 4, 7).BumpPatch());   // 1.4.8
```

`VersionDevelopmentStage` has `None`, `PreAlpha`, `Alpha`, `Beta`, `Rc` and `Final`. Only `PreAlpha` to `Rc` count as pre-release and appear in the text. `None` and `Final` both mean a release.

## LogLevel

`LogLevel` is a small enum for libraries that need a verbosity setting without depending on a logging framework: `None`, `Error`, `Warning` and `Information`.

```csharp
Console.WriteLine(string.Join(",", Enum.GetValues<LogLevel>()));
// None,Error,Warning,Information
```

## String values for enums

`[StringValue]` attaches a string, for display or a file format, to an enum member. `GetStringValue()` reads it. A member without the attribute gives an empty string.

```csharp
using Auxil.Attributes;
using Auxil.Utilities;

public enum Priority
{
    [StringValue("low")] Low,
    [StringValue("high")] High,
    Unlabelled,
}

Console.WriteLine(Priority.High.GetStringValue());              // high
Console.WriteLine(Priority.Unlabelled.GetStringValue().Length); // 0
Console.WriteLine(VersionDevelopmentStage.Beta.GetStringValue()); // beta
```

`GetStringValue` comes from `Auxil.Extensions`. The values are looked up once per enum type and then cached.

`EnumUtility<TEnum>` lists member names, optionally leaving some out:

```csharp
Console.WriteLine(string.Join(",", EnumUtility<Priority>.GetValueNames()));                       // Low,High,Unlabelled
Console.WriteLine(string.Join(",", EnumUtility<Priority>.GetValueNames([Priority.Unlabelled])));  // Low,High
```

## Dummy text

`Dummy` makes placeholder text for screens, fixtures and tests. There are two word sets in `DummyDataType`: `LoremIpsum` (Latin) and `EnglishGibberish` (rare English words that read as nonsense). The methods go from `Word` and `Words` through `Sentence`, `Sentences` and `Paragraph` to `Paragraphs`.

```csharp
using Auxil.Utilities.DummyUtility;

bool hasText = Dummy.Word(DummyDataType.LoremIpsum).Length > 0;   // True, a different word each run
```

Every method takes an optional last `Dice` argument from [Randomness](randomness.md). Without it the text is different every time. With a seeded `Dice` the text is the same every time, which is what you want in a snapshot test.

```csharp
Dice dice = Seed.From("docs").Dice();
Console.WriteLine(Dummy.Word(DummyDataType.LoremIpsum, dice));
// sed
Console.WriteLine(string.Join(" ", Dummy.Words(DummyDataType.EnglishGibberish, 4, Seed.From("docs").Dice())));
// underact prescapula oscheoplasty Muncerian
Console.WriteLine(Dummy.Sentence(DummyDataType.LoremIpsum, 4, 6, Seed.From("docs").Dice()));
// Platea porttitor dui augue.
Console.WriteLine(Dummy.Sentences(DummyDataType.EnglishGibberish, 2, " ", Seed.From("docs").Dice()));
// Prescapula oscheoplasty Muncerian phototrichromatic poststertorous duroquinone. Hammerdress driftless embouchure dihydroxy unpunishable unchapter upher Tanyoan unrefusingly Cucurbitaceae.
Console.WriteLine(Dummy.Paragraph(DummyDataType.LoremIpsum, 2, 3, Seed.From("docs").Dice()));
// Porttitor dui augue amet volutpat vulputate integer commodo mi torquent mauris consectetur. Volutpat primis elementum neque mattis litora nisi himenaeos lorem rutrum taciti.
```

The defaults are 3 words, 5 to 12 words per sentence, 3 sentences, 3 to 7 sentences per paragraph and 3 paragraphs. `Sentences` joins with a newline and `Paragraphs` with a blank line unless you pass a separator. Minimum and maximum counts are both inclusive.

Seeded output depends on the word lists and the dice in the Auxil version you use, so keep expected text in tests only if you pin the version.
