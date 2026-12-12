# Language

Grammar and text rules for eight languages: English, French, German, Russian, Greek, Japanese, Korean and Chinese. Use it for plurals, counts in words, articles, possessives, pronouns, ordinals, lists, and for counting words and sentences. The code lives in `Auxil.Language`. The rules for plurals, lists, number formats and number spelling are generated from the Unicode CLDR data (release 49), and text is split into words and sentences by Unicode UAX #29. See `THIRD-PARTY-NOTICES.md` for the licence.

Auxil keeps no dictionary of nouns. Where a language needs a fact about a noun that cannot be worked out from its spelling (its gender, its irregular plural, its counter word), you pass it in a [`Noun`](#noun). The language then applies the grammar.

Language objects are immutable and thread-safe. They never use the current culture.

## Choosing a language

`Languages` holds one object for each language. `Languages.All` lists them, and `Get` finds one by code, ignoring case, region and script.

```csharp
using Auxil.Language;

Languages.All.Select(l => l.Code + "=" + l.Name);
// en=English, fr=French, de=German, ru=Russian, el=Greek, ja=Japanese, ko=Korean, zh=Chinese

Languages.Get("en-GB").Name;     // "English"
Languages.Get("zh-Hans").Name;   // "Chinese"
Languages.TryGet("sv", out ILanguage? swedish); // false; swedish is null
Languages.Get("sv");             // throws ArgumentException: Unsupported language 'sv'.
```

`Languages.English`, `Languages.German` and the others have their own types (`English`, `German`, and so on). Those types carry the grammar that only one language has. The shared methods are on `ILanguage`, so code that takes an `ILanguage` works in every language.

## English

English has the most helpers. The rules come from word lists and rules for the usual exceptions.

```csharp
English en = Languages.English;

en.Plural("city");                  // "cities"
en.Plural("child");                 // "children"
en.Plural("person");                // "people"
en.PluralFor(1, "file");            // "file"
en.PluralFor(3, "file");            // "files"
en.Count(1000, "file");             // "1,000 files"
en.CountInWords(1, "file");         // "one file"
en.CountInWords(21, "city");        // "twenty-one cities"
en.CountInWords(0, "file");         // "no files"
```

`WithArticle` chooses "a" or "an" by sound, not by letter:

```csharp
en.WithArticle("hour");        // "an hour"
en.WithArticle("user");        // "a user"
en.WithArticle("FBI agent");   // "an FBI agent"
```

`Possessive` does not guess whether a noun is a plural, so you say so:

```csharp
en.Possessive("Maren");                                       // "Maren's"
en.Possessive("James");                                       // "James's"
en.Possessive("James", PossessiveStyle.ApostropheOnlyAfterS); // "James'"
en.Possessive("files", plural: true);                         // "files'"
en.Possessive("children", plural: true);                      // "children's"
```

`Verb` puts a verb in the simple present so that it agrees with a pronoun set:

```csharp
PronounSet she = en.Pronouns.She;
PronounSet they = en.Pronouns.They;

en.Verb("go", she);          // "goes"
en.Verb("go", they);         // "go"
en.Verb("be", she);          // "is"
en.Verb("be", en.Pronouns.I); // "am"
en.Verb("try", she);         // "tries"
en.Verb("give up", she);     // "gives up"
```

Other English helpers:

```csharp
en.TitleCase("the lord of the rings");           // "The Lord of the Rings"
en.TimeAgo(TimeSpan.FromMinutes(5));             // "five minutes ago"
en.TimeAgo(TimeSpan.FromDays(1));                // "yesterday"
en.TimeAgo(TimeSpan.FromDays(20));               // "two weeks ago"
en.TimeFromNow(TimeSpan.FromHours(3));           // "in three hours"
en.Roughly(37, "file");                          // "dozens of files"
```

`TimeAgo` has no calendar: it rounds down, so "yesterday" means one day ago.

## Pronouns

English pronouns are `PronounSet` records with the forms and the verb forms that agree with them: `He`, `She`, `They`, `It`, `I`, `You` and `We`. Make your own with `Custom`.

```csharp
PronounSet she = Languages.English.Pronouns.She;
she.Subject;          // "she"
she.Object;           // "her"
she.Possessive;       // "her"
she.PossessiveAlone;  // "hers"
she.Reflexive;        // "herself"
she.Is;               // "is"
she.Has;              // "has"

PronounSet they = Languages.English.Pronouns.They;
they.Is;              // "are"
they.Was;             // "were"
they.Reflexive;       // "themselves"

PronounSet ze = Languages.English.Pronouns.Custom("ze", "hir", "hir", "hirs", "hirself", false);
Languages.English.Verb("go", ze); // "goes"
```

The other languages have a `Pronouns` catalog of `PronounForms` with `He`, `She`, `They`, `TheyFeminine`, `It` and `Neutral`. A set that a language does not have is null: French has no `It` (use `He` or `She` to match the noun) and only French has a `Neutral` ("iel"). A slot that is not one fixed word, such as the French possessive, is null as well; use the language's `Possessive` method.

```csharp
Languages.German.Pronouns.She.Subject;    // "sie"
Languages.French.Pronouns.She.Subject;    // "elle"
Languages.Russian.Pronouns.She.Subject;   // "она"
Languages.Korean.Pronouns.She.Subject;    // "그녀"
Languages.Japanese.Pronouns.She.Subject;  // "彼女"
Languages.Chinese.Pronouns.She.Subject;   // "她"
Languages.French.Pronouns.Neutral?.Subject; // "iel"
```

## Noun

A `Noun` is the text plus the facts a language needs. Only `Text` is required.

<!-- output -->
```csharp
public sealed record Noun(
    string Text,
    Gender Gender = Gender.None,
    string? Plural = null,
    string? Counter = null,
    bool NoElision = false);
```

`Gender` is used by French and German (`Masculine`, `Feminine`, `Neuter`). `Plural` is required for a German plural and optional in French. `Counter` is the counter word in Japanese and Chinese. `NoElision` is for French nouns that start with an aspirated h, such as "héros".

## German and French

Both give the article and the possessive of a noun, in the nominative case only. A noun without the gender the language needs throws `ArgumentException`.

```csharp
German de = Languages.German;
Noun file = new("Datei", Gender.Feminine, Plural: "Dateien");

de.WithArticle(file);                         // "die Datei"
de.WithArticle(file, definite: false);        // "eine Datei"
de.WithArticle(file, plural: true);           // "die Dateien"
de.Possessive(de.Pronouns.She, file);         // "ihre Datei"
de.Possessive(de.Pronouns.He, file, plural: true); // "seine Dateien"
de.WithArticle(new Noun("Datei"));            // throws: The German noun 'Datei' needs a Gender.
```

```csharp
French fr = Languages.French;
Noun ville = new("ville", Gender.Feminine);
Noun ecole = new("école", Gender.Feminine);
Noun heros = new("héros", Gender.Masculine, NoElision: true);

fr.WithArticle(ville);                        // "la ville"
fr.WithArticle(ecole);                        // "l'école"
fr.WithArticle(heros);                        // "le héros"
fr.WithArticle(ville, definite: false);       // "une ville"
fr.WithArticle(ville, plural: true);          // "les villes"
fr.Possessive(fr.Pronouns.She, ville);        // "sa ville"
fr.Possessive(fr.Pronouns.He, ecole);         // "son école"
fr.Possessive(fr.Pronouns.They, ville, plural: true); // "leurs villes"
```

## Counting nouns in other languages

`ByCount` picks the form of a noun for a count by the CLDR plural category of the language. Any category you leave out uses `Other`. The number itself is not written.

```csharp
Russian ru = Languages.Russian;
PluralForms fileForms = new() { One = "файл", Few = "файла", Many = "файлов", Other = "файла" };

ru.ByCount(1, fileForms);    // "файл"
ru.ByCount(2, fileForms);    // "файла"
ru.ByCount(5, fileForms);    // "файлов"
ru.ByCount(21, fileForms);   // "файл"
ru.ByCount(1.5m, fileForms); // "файла"

ru.PluralOf(2);                 // Few
Languages.English.PluralOf(1);  // One
Languages.English.PluralOf(1.0m); // Other: a decimal keeps its trailing zeros
Languages.English.OrdinalPluralOf(3); // Few
```

Japanese and Chinese count with a counter word. `Count` writes digits and `CountInWords` writes the number in words. Japanese does not return the noun, because it usually comes first with its own particle. Without `Noun.Counter`, a default is used.

```csharp
Noun cat = new("猫", Counter: "匹");
Languages.Japanese.Count(2, cat);           // "2匹"
Languages.Japanese.CountInWords(2, cat);    // "二匹"
Languages.Japanese.CountInWords(2, new Noun("本")); // "二つ"

Noun zhCat = new("猫", Counter: "只");
Languages.Chinese.Count(2, zhCat);          // "2只猫"
Languages.Chinese.CountInWords(2, zhCat);   // "两只猫"
```

## Korean particles

Korean particles depend on whether the last syllable ends in a consonant. `Korean` has a method for each one.

```csharp
Korean ko = Languages.Korean;

ko.Direction("서울");   // "서울로"
ko.Direction("집");     // "집으로"
ko.Topic("책");         // "책은"
ko.Topic("나무");       // "나무는"
ko.Subject("책");       // "책이"
ko.Object("나무");      // "나무를"
ko.And("책");           // "책과"
ko.Or("나무");          // "나무나"
```

A word that ends in a Latin letter gets the combined form, such as "Kim은(는)". `With` is the same as `And`, and `AndInformal` gives 이랑 or 랑.

## Numbers in words and ordinals

Every language spells numbers with the CLDR rules. `NumberInWords` uses the default rule set (`spellout-numbering`).

```csharp
Languages.English.NumberInWords(1234);  // "one thousand two hundred thirty-four"
Languages.English.OrdinalInWords(21);   // "twenty-first"
Languages.English.OrdinalNumber(21);    // "21st"
Languages.English.OrdinalNumber(12);    // "12th"

Languages.German.NumberInWords(1234);   // "eintausendzweihundertvierunddreißig"
Languages.German.OrdinalNumber(21);     // "21."
Languages.French.NumberInWords(80);     // "quatre-vingts"
Languages.French.OrdinalNumber(1);      // "1er"
Languages.Japanese.NumberInWords(1234); // "千二百三十四"
Languages.Korean.NumberInWords(21);     // "이십일"
Languages.Greek.OrdinalNumber(3);       // "3ος"
```

Some languages have rule sets for gender or case. `NumberRuleSets` lists the names, and `NumberInWords(number, ruleSet)` uses one. An unknown name throws `NotSupportedException`.

```csharp
Languages.Russian.NumberInWords(21);                              // "двадцать один"
Languages.Russian.NumberInWords(21, "spellout-cardinal-feminine"); // "двадцать одна"
```

## Lists

`JoinList` joins items with the words and punctuation of the language. `ListStyle` is `And`, `Or` or `Unit`.

```csharp
Languages.English.JoinList(["a", "b", "c"]);                 // "a, b, and c"
Languages.English.JoinList(["a", "b", "c"], ListStyle.Or);   // "a, b, or c"
Languages.English.JoinList(["a", "b"]);                      // "a and b"
Languages.German.JoinList(["Äpfel", "Birnen", "Kirschen"]);  // "Äpfel, Birnen und Kirschen"
Languages.French.JoinList(["pommes", "poires", "cerises"], ListStyle.Or); // "pommes, poires ou cerises"
```

## Words, sentences and frequency

Words and sentences follow Unicode UAX #29, with the language's CLDR abbreviations for sentences. A hyphen between letters makes one word ("well-known"), apostrophes inside a word stay ("isn't"), and punctuation is dropped. A line break always ends a sentence. Chinese and Japanese have no spaces, so they are split into single characters (kana runs for katakana) for now.

```csharp
ILanguage en = Languages.English;
string text = "Dr. Lee wrote 3 well-known books. Don't you know? It's in the book, the one by the river!\nA last line without punctuation";

en.Words("It's a well-known city, isn't it?");  // It's, a, well-known, city, isn't, it
en.CountWords(text);                            // 23
en.CountSentences(text);                        // 4
en.Sentences(text);
// "Dr. Lee wrote 3 well-known books.", "Don't you know?",
// "It's in the book, the one by the river!", "A last line without punctuation"

en.CountUniqueWords("The cat and the Cat sat. The end");  // 5
en.WordFrequency("The cat and the Cat sat. The end");
// the=3, cat=2, and=1, end=1, sat=1
```

Counting ignores case with the language's culture, and `WordFrequency` keys are lower-cased. `WordRanges` and `SentenceRanges` give the same results as ranges of a `ReadOnlySpan<char>`, without allocating.

## Capitalisation and shortening

`CapitalizeSentences` capitalises the first letter of every sentence, skipping leading quotes and brackets. It knows abbreviations, so "Mr. smith" is left alone. Each line starts a sentence. Japanese, Korean and Chinese have no case and are returned unchanged.

```csharp
en.CapitalizeSentences("hello there. it works. yes! mr. smith agrees.\nnew line");
// "Hello there. It works. Yes! Mr. smith agrees.\nNew line"

en.CapitalizeSentences("\"hi,\" she said. \"yes.\"");
// "\"Hi,\" she said. \"Yes.\""

en.Capitalize("éclair");   // "Éclair"
Languages.German.Capitalize("straße"); // "Straße"
```

`Shorten` cuts at the last word that fits, never splits a grapheme, and adds the ellipsis within the length. It throws `ArgumentOutOfRangeException` when `maxLength` is shorter than the ellipsis.

```csharp
en.Shorten("The quick brown fox jumps over the lazy dog", 20); // "The quick brown fox…"
```

## Content words and similarity

`ContentWords` lower-cases a text, removes stop words and stems it. Only English has a stop list and a stemmer so far; the other languages only lower-case. `Similarity` compares two texts from 0 to 1 using their content words.

```csharp
en.ContentWords("The cats are running quickly through the cities"); // cat, run, quick, citi
en.Similarity("The quick brown fox", "A quick brown fox!");           // 1
en.Similarity("cats sleep", "dogs bark");                            // 0
```

## In templates

[Templates](templates.md) use these rules: `{count.count_in_words("file")}`, `{user.verb("go")}` and `{item.with_article}` call the methods on this page for the schema's language.
