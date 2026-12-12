# Text

String, `StringBuilder` and regular expression helpers, plus a small fuzzy matcher and a fluent regex builder. Reach for it when you need to cut, count or reshape text without splitting an emoji, convert names between camelCase, PascalCase and snake_case, or rank a list of words by how close they are to a query. The extension members live in `Auxil.Extensions`; the option types, `FuzzySearch`, `RegexBuilder` and `RegexLibrary` live in `Auxil.Common.Text`.

Two rules apply across the whole module:

- **Characters are grapheme clusters.** `Left`, `Right`, `RemoveLeft`, `RemoveRight`, `CountCharacters` and `StringBuilder.RemoveLast` count what a reader sees as one character. An emoji, an accented letter written with a combining mark and a `\r\n` pair are each one character, and a cut never leaves half of one. `Length` still counts UTF-16 units.
- **Parsing and casing use the invariant culture.** `Parse<T>`, `TryParse<T>` and the case conversions give the same result on every machine. Pass an `IFormatProvider` when you want a specific culture.

Word and sentence counting is not here. It lives in the Language module: see [Language](language.md) (`Languages.English.CountWords(text)` and related members).

## Cutting and counting

`Left` and `Right` take the first or last characters. `RemoveLeft` and `RemoveRight` drop them. `CountCharacters` counts without line endings by default.

```csharp
using Auxil.Common.Text;
using Auxil.Extensions;

"🙂🙂".Left(1);                        // "🙂"
"café".Right(1);                 // "é"
"🙂🙂abc".RemoveLeft(1);               // "🙂abc"
"abc🙂".RemoveRight(1);                // "abc"
"a🙂b".Length;                         // 4
"a🙂b".CountCharacters();              // 3
"é".CountCharacters();           // 1
"a\r\nb".CountCharacters();            // 2
"a\r\nb".CountCharacters(new TextOptions { ExcludeEndLineCharacters = false }); // 3
"a-b-c".CountCharacters(new TextOptions { CharactersToExclude = ['-'] });       // 3
```

`RemoveLeft`, `RemoveRight` and `StringBuilder.RemoveLast` treat a `\r\n` pair as one character. Pass `treatNewLineAsSingle: false` (`treatEndCharacterAsOne: false` on the builder) to count it as two.

```csharp
"ab\r\n".RemoveRight(1);                // "ab"
"ab\r\n".RemoveRight(1, false).Length;  // 3
```

`Left(0)` and `Right(0)` return an empty string. `CountCharacters`, `RemoveLeft` and `RemoveRight` throw `ArgumentNullException` for a null string.

## Case conversion

`ToCamelCase`, `ToPascalCase` and `ToSnakeCase` split text into words first. Any character that is not a letter or digit ends a word, and so does a capital after a lowercase letter, the end of an acronym (`XMLHttp` is `XML` and `Http`) and a change between letters and digits. Text with no letter or digit gives an empty string.

```csharp
"hello world".ToCamelCase();       // "helloWorld"
"XMLHttpRequest".ToCamelCase();    // "xmlHttpRequest"
"user_first-name".ToPascalCase();  // "UserFirstName"
"HelloWorld ABC".ToSnakeCase();    // "hello_world_abc"
"order2Items".ToSnakeCase();       // "order_2_items"
"...".ToSnakeCase();               // ""
```

The conversions use the invariant culture, so `"TITLE".ToSnakeCase()` is `"title"` even when the current culture is Turkish.

`Capitalize()` upper-cases only the first letter, using title case, and keeps combining marks.

```csharp
"élan".Capitalize();   // "Élan"
"ǆ".Capitalize();      // "ǅ"
```

## Parsing

`Parse<T>` and `TryParse<T>` work for any `IParsable<T>` and read with `CultureInfo.InvariantCulture` unless you pass a provider.

```csharp
using System.Globalization;

"1.5".Parse<double>();                                // 1.5
"1,5".Parse<double>(new CultureInfo("de-DE"));        // 1.5
"42".TryParse<int>(out int count);                    // true, count is 42
"abc".TryParse<int>(out int missing);                 // false
"abc".Parse<int>();                                   // throws FormatException
```

`ToEnum<TEnum>(defaultValue, ignoreCase: true)` parses a member name and returns the default when it fails.

## Searching and slicing

```csharp
"banana".AllIndexesOf("ana");              // [1, 3]  (overlapping matches count)
"aAa".AllIndexesOf("a", ignoreCase: true); // [0, 1, 2]
"a".AllIndexesOf("");                      // throws ArgumentException

"foo.txt.bak".RemoveSuffix(".txt");        // "foo.txt.bak"  (only a real suffix is removed)
"report.txt".RemoveSuffix(".txt");         // "report"
"https://example.com".RemovePrefix("https://"); // "example.com"

"name".SurroundWith("\"");                 // "\"name\""
"x".SurroundWith("<", ">");                // "<x>"
"a".Suffix("b");                           // "ab"
"a".Prefix("b");                           // "ba"

"Hello {name}, welcome".GetTextInCurlyBraces();      // "name"
"She said \"hi there\" and left".GetTextInQuotes();  // "hi there"
"It's 'here'".GetTextInQuotes();                     // "here"
"He said “well” today".GetTextInQuotes();            // "well"
```

`GetTextInQuotes` understands straight and curly quotes and does not treat an apostrophe inside a word as a quote mark.

`GetEndBoundary(index)` and `GetStartBoundary(index)` find where the word around an index ends or starts. Both return `-1` when the index is out of range or sits on a separator. An overload takes extra boundary characters.

```csharp
"hello world".GetEndBoundary(0);          // 4
"hello world".GetStartBoundary(8);        // 6
"hello world".GetEndBoundary(5);          // -1  (index 5 is the space)
"foo.bar baz".GetEndBoundary(0, ['.']);   // 2
```

### IsBetween

`IsBetween` tells you whether the first occurrence of some text is inside a pair of delimiters. Nested pairs are matched, and an escape character can switch a delimiter off.

```csharp
"call(foo, bar)".IsBetween("foo", '(', ')');                       // true
"(x) abc (y)".IsBetween("abc", '(', ')');                          // false
@"\(foo)".IsBetween("foo", '(', ')', canBeEscaped: true, escapeChar: '\\'); // false
"[a]".IsBetween(new IsBetweenSearchOptions
{
    TextToFind = "a", LeftDelimiter = '[', RightDelimiter = ']',
});                                                                // true
```

## Cleaning text

```csharp
"Crème brûlée, Łódź, Øre".RemoveDiacritics();   // "Creme brulee, Lodz, Ore"
"Hello, world! (1+1)".RemoveAllPunctuation();   // "Hello world 11"
"a  b   c".RemoveConsecutiveDuplicates(' ');    // "a b c"
"a--b__c".RemoveConsecutiveDuplicates(['-', '_']); // "a-b_c"
"a-b_c".Remove(['-', '_']);                     // "abc"
"a-b-c".Remove("-");                            // "abc"
@"src\app\main.cs".ToForwardSlash();            // "src/app/main.cs"
```

`RemoveDiacritics` also maps `Ø`, `Ł`, `Đ`, `Æ` and `Œ` by hand. `ß` is left as it is.

## Checks

```csharp
"ABC".IsAllUpper;             // true
"123".IsAllUpper;             // false  (no cased letter)
"abc1".IsAllLower;            // true
"".IsAllLower;                // false
"abc123".IsAlphanumeric();    // true
"abc 123".IsAlphanumeric();   // false
"".IsAlphanumeric();          // false
"abc".LastIndex;              // 2
"".LastIndex;                 // -1
((string?)null).IsNullOrEmpty();  // true
" ".IsNullOrWhiteSpace();         // true
```

## Lines and newlines

`GetLines` splits on any line ending and drops empty lines unless you pass `removeEmptyLines: false`. `GetNewLineType` returns a `NewLineCharacter`: `None`, `LineFeed`, `CarriageReturn`, `CarriageReturnLineFeed` or `Mixed`.

```csharp
"a\n\nb\r\nc".GetLines();                  // ["a", "b", "c"]
"a\n\nb".GetLines(removeEmptyLines: false); // ["a", "", "b"]
"a\nb\r\nc\rd".EndLineCount();             // 3
"one\ntwo\n\nthree\n   \nfour".CountParagraphs(); // 3
"a\r\nb".GetNewLineType();                 // CarriageReturnLineFeed
"a\nb\r\nc".GetNewLineType();              // Mixed
"abc".GetNewLineType();                    // None
```

`CountParagraphs` treats lines that hold only white space as blank, and returns 0 for white space.

## ContextualSplit

`ContextualSplit` splits on separator characters like `string.Split`, and can also split acronym runs and number runs into their own entries. An empty separator array means a single space.

```csharp
"helloWorld ABC 12".ContextualSplit([' ']);
// ["helloWorld", "ABC", "12"]

"Split with acronymsABCTand".ContextualSplit([' '],
    new ContextualStringSplitOptions { IncludeAcronyms = true, RemoveEmptyEntries = true });
// ["Split", "with", "acronyms", "ABCT", "and"]

"abc123def 5".ContextualSplit([' '], new ContextualStringSplitOptions { IncludeNumbers = true });
// ["abc", "123", "def", "5"]

" a , b ,, c ".ContextualSplit([','],
    new ContextualStringSplitOptions { TrimEntries = true, RemoveEmptyEntries = true });
// ["a", "b", "c"]
```

For turning a name into words, use the case conversions above: they follow different rules.

## Common subsequence

`LongestCommonSubsequence` returns the longest run of characters that appear in both texts in the same order, not necessarily next to each other. `LongestCommonSubsequenceLength` returns only the length and uses memory in proportion to the shorter text. Both compare grapheme clusters.

```csharp
"kitten".LongestCommonSubsequence("sitting");        // "ittn"
"kitten".LongestCommonSubsequenceLength("sitting");  // 4
```

## StringBuilder

`StringBuilderExtensions` adds chained helpers. Line endings come from `NewLineCharacter` and default to `\n`.

```csharp
StringBuilder sb = new();
sb.Append("Name").NewLine().Tab().Append("value").AppendWithNewLine(";", NewLineCharacter.CarriageReturnLineFeed);
// "Name\n\tvalue;\r\n"

sb.Clear().Append("abc🙂").RemoveLast();       // "abc"
sb.Clear().Append("world").Prepend("hello ");  // "hello world"
sb.PeekBack(3);                                // "rld"
sb.IsEmpty;                                    // false
StringBuilder copy = sb.Duplicate();           // an independent copy
```

`RemoveLast(count, treatEndCharacterAsOne)` counts grapheme clusters like `RemoveRight`. `PeekBack` returns an empty string when the count is below one or larger than the builder. `Tab(level)` appends tab characters.

Repeating text is on `string` and `char`:

```csharp
"ab".Repeat(3);   // "ababab"
'-'.Repeat(4);    // "----"
```

`char` has no other helpers; call `char.IsLetter(c)` and friends directly.

## FuzzySearch

`FuzzySearch` ranks a list of words by how close they are to a query. The score rewards a matching start, a matching end, a similar length and a long common subsequence, all measured in grapheme clusters. Results come back best first. A blank query gives an empty list.

```csharp
FuzzySearch search = new(["apple", "apply", "ape", "banana", "grape"]);

foreach (FuzzySearchResult result in search.FindMatches("appel", new FuzzySearchOptions { MaxResults = 3 }))
{
    Console.WriteLine($"{result} score={result.Score}/{result.MaxScore}");
}
// (70%) apple score=7/10
// (70%) apply score=7/10
// (62%) ape score=5/8
```

`FuzzySearchResult` has `Text`, `Score`, `MaxScore` and `ScorePercentage` (rounded). Options:

| Option | Default | Meaning |
| --- | --- | --- |
| `CaseInsensitive` | `true` | Ignore case when matching. |
| `MaxResults` | `1000` | Cap on results; `0` returns all. |
| `UseParallel` | `false` | Score with PLINQ for long lists. |
| `IgnoreCharacters` | space, tab, `\r`, `\n` | Stripped from the query and the words. |
| `WordStartScore`, `WordEndScore`, `LengthScore` | 2, 2, 1 | Weights for the start, end and length parts. |

```csharp
new FuzzySearch(["Apple"]).FindMatches("APPLE");                                       // (100%) Apple
new FuzzySearch(["Apple"]).FindMatches("APPLE", new FuzzySearchOptions { CaseInsensitive = false }); // (20%) Apple
```

Auxil uses the same matcher internally for "did you mean" hints in error messages, such as an unknown name in an expression. That helper is not public; for your own hints, take the first `FuzzySearch` result and compare its `ScorePercentage` with a threshold.

## RegexBuilder

`RegexBuilder` builds a pattern with chained calls. Plain text is escaped by default. Anchors such as `StartOfString` and `EndOfString` are kept apart from the body, so they always sit at the ends however you order the calls.

```csharp
RegexBuilder date = new RegexBuilder()
    .StartOfString()
    .Capture("year", new RegexBuilder().AnyDigit().Exactly(4))
    .Text("-")
    .Capture("month", new RegexBuilder().AnyDigit().Exactly(2))
    .EndOfString();

date.GetRegexPattern();   // @"\A(?<year>\d{4})-(?<month>\d{2})\Z"
date.IsMatch("2026-12");  // true

RegexResult match = date.Match("2026-12");
match.Success;                  // true
match.GetString("year");        // "2026"
match.GetString("month");       // "12"
match.GetCompleteMatch();       // "2026-12"
match.StartIndex;               // 0
match.EndIndex;                 // 7  (one past the last character)
date.Match("nope").Success;     // false
```

More members:

```csharp
RegexBuilder word = new RegexBuilder().Boundary().AnyLetter().OneOrMore().Boundary();
word.Count("one two three");                     // 3
word.Matches("one two");                         // two RegexResult values: "one", "two"

new RegexBuilder().Library(RegexLibrary.INTEGER).Replace("a 5 b -7", "#");  // "a # b #"
new RegexBuilder().Text("a.b").GetRegexPattern();                           // @"a\.b"
new RegexBuilder().AnyBetween("cat", "dog").GetRegexPattern();              // "(?>cat|dog)"
new RegexBuilder().AnyDigit().Between(2, 4).GetRegexPattern();              // @"\d{2,4}"
```

`SetRegexOptions` and `SetRegexTimeout` set the options and match timeout of the compiled `Regex`. `GetRegex()` caches the compiled regex until the pattern, options or timeout change. `Between(min, max)` throws `ArgumentOutOfRangeException` when `min` is below zero or above `max`.

## Regex extensions and RegexLibrary

`BetterMatch` and `BetterMatches` run a `Regex` and return `RegexResult` values with every named group in a dictionary, so you do not have to touch `Match` and `Group` objects.

```csharp
using System.Text.RegularExpressions;

Regex pair = new(@"(?<key>\w+)=(?<value>\w+)");

RegexResult first = pair.BetterMatch("color=red");
first.GetString("key");     // "color"
first.GetString("value");   // "red"
first.StartIndex;           // 0
first.EndIndex;             // 9

pair.BetterMatches("a=1 b=2");   // two results: "a=1" and "b=2"
```

`GetString` returns an empty string for a group that does not exist. A failed match gives a result with `Success` set to `false`. `RegexResult` compares by value, groups included.

`RegexLibrary` holds pattern fragments as constants: `INTEGER`, `FLOAT`, `UNSIGNED_INTEGER`, `HEX_COLOR`, `IDENTIFIER`, `WITHIN_DOUBLE_QUOTES`, `WITHIN_SINGLE_QUOTES`, `PUNCTUATION`, `LINE_BREAK` and the common tokens such as `ANY_LETTER` and `BOUNDARY`.

```csharp
Regex.IsMatch("#aabbcc", "^" + RegexLibrary.HEX_COLOR + "$");                       // true
Regex.Match("x foo_bar9", RegexLibrary.IDENTIFIER).Value;                           // "x"
Regex.Match("say \"hi\"", RegexLibrary.WITHIN_DOUBLE_QUOTES).Groups["content"].Value; // "hi"
```

For plain strings, `RegexEscape()` and `RegexReplace(pattern, replacement[, options])` are shortcuts for `Regex.Escape` and `Regex.Replace`.

```csharp
"a.b*c".RegexEscape();                                       // @"a\.b\*c"
"a1b22".RegexReplace(@"\d+", "#");                           // "a#b#"
"Hello".RegexReplace("hello", "bye", RegexOptions.IgnoreCase); // "bye"
```

See also [Extensions](extensions.md) for the non-text members and [Language](language.md) for word and sentence counting.
