# Language word lists

Hand-written word data for `Auxil.Language`, one folder per language. Only `en` exists so far.
`tools/language/generate.cs` turns these files into `Auxil/Language/Generated/EnglishWords.g.cs`, and the build fails when that file is stale.
To change a list: edit the JSON, run `dotnet run tools/language/generate.cs`, and add a test case.

Rules for every file: JSON, entries lower case, sorted by ordinal order, no duplicates. The generator rejects a file that breaks this.
The suffix and sound rules themselves are code in `Auxil/Language/English.*.cs`; these files only hold the exceptions and word lists.

## `en/`

| File | Kind | What it holds |
| --- | --- | --- |
| `irregular-plurals.json` | singular to plural | Nouns with an irregular plural: child to children, cactus to cacti, quiz to quizzes. |
| `unchanged-plurals.json` | list | Nouns whose plural is the same word: fish, sheep, news, scissors. |
| `ves-plurals.json` | list | Nouns in f or fe that take ves: wolf, knife, life. Other nouns in f take s (roof, chief). |
| `oes-plurals.json` | list | Nouns in o that take es: potato, hero. Other nouns in o take s (photo, piano). |
| `plain-s-plurals.json` | list | Nouns in ch that take s, not es: stomach, monarch. |
| `compound-suffixes.json` | list | Plural words that also end a solid compound (policewoman, midwife). Must be in `irregular-plurals.json` or `ves-plurals.json`. |
| `not-compounds.json` | list | Words that end like a compound but are not one: human, German. |
| `head-first-compounds.json` | list | Compounds whose first word takes the plural. An entry starting with a space or hyphen (`-in-law`, ` of `) pluralises the word before it; a whole compound (`passer-by`) pluralises its first word. |
| `article-an-prefixes.json` | list | Word starts that take "an" although the letter is a consonant: hour, honest, heir. |
| `article-a-prefixes.json` | list | Word starts that take "a" although the letter is a vowel (yoo sound): uni-, use-, eu-. |
| `article-a-words.json` | list | Whole words that take "a" although they start with a vowel (w sound), also when written in capitals: one, once, ewe. |
| `article-acronym-words.json` | list | Acronyms said as words, so "a NASA", not "an NASA". |
| `title-minor-words.json` | list | Words that stay lower case inside a title: short prepositions, articles and conjunctions, close to Chicago style (a, the, and, of, in, with, from, than). "up" is left out because it is usually a verb particle ("What Are You Up To"). |
| `verb-third-person.json` | base to form | Irregular verbs after he, she, it: go to goes, have to has. |
| `verb-modals.json` | list | Verbs that never change with the subject: can, must, will. |
| `stopwords.json` | list | Common English function words and contractions, dropped by `ContentWords` and `Similarity`. Generated into `EnglishStopWords.g.cs`. |
| `abbreviations.json` | list | Abbreviations added to the CLDR sentence break suppressions: no sentence ends after them. Case matters; the generator merges them into `SentenceSuppressions.g.cs`. |
| `abbreviations-ignore.json` | list | CLDR suppressions that are ordinary words ("Go.", "Is.", "I."), dropped so a break after them is real. `de/` has one too. |
