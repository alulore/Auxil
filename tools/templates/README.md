# Template tools

- `dotnet run tools/templates/check.cs -- <schema.json> <templates.json> [--strict] [--empty-slots]` loads a schema and a set of templates the way the game would, prints every error, warning and render issue, and exits 1 on any error. `--strict` also exits 1 on warnings and render issues, and `--empty-slots` turns on the C008 check. Exit 2 means the arguments were wrong.
- `dotnet run -c Release tools/templates/bench.cs` times rendering (use Release, Debug numbers mean nothing).
- `sample/` holds a working schema and templates (`schema.json`, `templates.json`, exits 0) and a deliberately broken set (`broken.json`, exits 1) that shows most of the codes below.

```
dotnet run tools/templates/check.cs -- tools/templates/sample/schema.json tools/templates/sample/templates.json
dotnet run tools/templates/check.cs -- tools/templates/sample/schema.json tools/templates/sample/broken.json
```

## Schema JSON

```json
{
	"language": "en",
	"slots": [
		{ "name": "name", "type": "text" },
		{ "name": "target", "type": "text", "properties": ["obj", "poss"] },
		{ "name": "tired", "type": "flag" },
		{ "name": "mood", "type": "number", "min": 0, "max": 1 },
		{ "name": "tie", "type": "oneOf", "values": ["none", "friend", "lover"] },
		{ "name": "hero", "type": "person" }
	]
}
```

- `type` is `text`, `flag`, `number`, `person`, `noun` or `oneOf`. `properties` is only for `text`, `min` and `max` (both optional) only for `number`, and `values` (at least one) only for `oneOf`. A `person` or `noun` slot takes no other key. Any other key is an error.
- `language` (optional, default `en`) is a language code: `en`, `fr`, `de`, `ru`, `el`, `ja`, `ko` or `zh` (a region such as `de-AT` is ignored). Every template parsed with the schema is checked for that language.
- Only the built-in transforms `cap`, `upper` and `lower` and the grammar members below exist in JSON schemas. Transforms with code (`TemplateSchema.Transform`) need the C# API. Grammar names (`plural`, `count`, `owner`, `verb` and so on) cannot be reused as a property or transform name.
- `TemplateSchema.FromJson` throws `JsonException` for bad JSON or an invalid schema, and `ArgumentException` for name clashes such as a duplicate slot or a reserved word.

## Templates JSON

An object of `"name": "text"`. A name starts with a letter or `_` and may contain letters, digits, `_`, `.` and `-`. `{>name}` inserts another template.

## Template syntax

| Syntax | Meaning |
| --- | --- |
| `{name}`, `{name.prop}`, `{name.prop.cap}` | a slot, a property of it, then transforms |
| `{name.transform(arg)}` | a transform with arguments: a slot name, a number or `"quoted text"` |
| `{hero.subject}`, `{hero.verb("look")}` | the grammar members of a person, text or number slot, see below |
| `{Grand\|Lovely\|Fine}` | a choice; options may hold slots, optionals and other choices |
| `[ and {name}]` | shown only when every slot inside, nested ones too, has a value |
| `{if expr}..{else if expr}..{else}..{end}` | conditions, nestable |
| `{>name}` | inserts the named template from the library |
| `{{` `}}` `[[` `]]` | a literal `{` `}` `[` `]` |

Expressions: flags, `==` `!=` `<` `<=` `>` `>=` on numbers (against a number or another number slot), `==` and `!=` on text and one-of slots, `and`, `or`, `not`, brackets, `true`, `false`. Precedence is `not`, then comparison, then `and`, then `or`. `not` applies to the next flag, bracket or `not`, so write `not (mood > 0.5)`.

Quoted transform arguments are opaque: `{name.suffix("a|b")}` and `{name.suffix("}")}` are slots, not a choice or a broken tag.

Two rules about the escapes: `{{` and `}}` only mean a literal brace outside every `{ }` group, and `]]` only means a literal bracket outside every `[ ]` group. Inside a choice or an optional, a single `}` or `]` always closes. To start a choice option with a slot write a space, as in `{ {name}|you}`.

Rendered text is tidied: repeated spaces collapse, there is no space before `, . ! ? ; :` or inside brackets and quotes, `,,` and `, .` collapse, the ends are trimmed and every sentence starts with a capital letter, using the schema language's `CapitalizeSentences` (it knows abbreviations such as "Mr.", and languages without case are unchanged). `TemplateTidy.CapitalizeSentences` switches this off.

## Grammar

A schema has a language (English unless you pass another to `new TemplateSchema(language)` or set `"language"` in JSON). Its grammar members need no declaration, and each works on certain slot kinds. They only work directly on the slot (`{n.in_words}`); after one member or transform the value is plain text, so `{n.in_words.with_article}` is fine but `{target.subject.object}` is not. `cap`, `upper`, `lower` and your own transforms work anywhere.

Person slots (`.Person("hero")`) are set with `values.Person("hero", "Maren", Languages.English.Pronouns.She)` (a `PronounSet`) in an English schema and with `PronounForms` in every other language, such as `values.Person("hero", "Maren", Languages.French.Pronouns.She)`; the other way round is an `ArgumentException`:

| Member | Renders (Maren, she) |
| --- | --- |
| `{hero}`, `{hero.name}` | Maren |
| `{hero.subject}` `{hero.object}` `{hero.possessive}` `{hero.possessive_alone}` `{hero.reflexive}` | she, her, her, hers, herself |
| `{hero.is}` `{hero.was}` `{hero.has}` (English) | is, was, has |
| `{hero.owner}` (English) | Maren's |
| `{hero.topic}` and the other particles (Korean) | 마렌은 |
| `{hero.verb("look")}` (English) | looks (they: look) |

`name`, `subject`, `object` and `reflexive` exist in every language. `possessive` and `possessive_alone` exist where the language has them as one fixed word, which is a parse error (T042) where no pronoun set of the language has it: French and German `possessive` (it depends on the possessed noun; use the language's `Possessive` method in code), French, German and Greek `possessive_alone`. Where only some sets lack it (Korean `it` has no `possessive_alone`) the member renders as nothing for that set.

Noun slots (`.Noun("animal")`, set with `values.Noun("animal", new Noun("loup", Gender.Masculine))`) hold a `Noun`: the text with the gender, plural and counter its language needs. `{animal}` is the text. In English, French and German: `with_article` ("a wolf", "un loup", "ein Wolf"), `with_definite_article` ("the wolf", "le loup", "der Wolf") and `plural` / `plural(count)` (the noun's own plural, else English `Plural` or the French rule; German has no rule, so it needs `Noun.Plural`). On a person slot, `possessive_of(animal)` and `possessive_of(animal, count)` give "her wolf / her wolves", "son loup / ses loups", "sein Wolf / seine Katze". On a number slot a noun slot is the argument of `count(animal)` ("3 wolves", "3 loups", "3 Wölfe", Japanese "3匹", Chinese "3只猫"; English, French, German, Japanese, Chinese) and `count_in_words(animal)` ("three wolves", "trois loups", "une maison" with the noun's gender, "drei Wölfe", "ein Haus", "三匹", "三只猫"; all five languages; 0 is "no wolves", "zéro loup", "null Wölfe"). The quoted forms `count("wolf")` and a text slot as the noun stay English-only. A noun that lacks what the language needs (a French or German gender, a German plural) renders as nothing for that member, never throws, and `TemplateCheck` reports it as C009; an unset noun renders as nothing, and `count` of it is just the number.

Text and one-of slots (English): `with_article` ("an old lantern"), `plural` and `plural(count)` where the count is a number slot or a whole number ("wolves"; "wolf" when the count is 1), `owner` ("the smith's"), `title_case`, `verb("look")` ("looks": always third person singular, the text is not used).

Korean templates: `topic` (은/는), `as_subject` (이/가), `as_object` (을/를), `and` and `with` (와/과), `direction` (으로/로), `or` (이나/나) and `and_informal` (이랑/랑) on text, one-of and person slots (on a person they attach to the name; `subject` and `object` are the pronouns, which is why the particles are `as_subject` and `as_object`). A word without a known sound gets the combined form, "none은(는)".

Number slots: `in_words` ("twenty-one"), `ordinal` ("21st"; French "21e") and `ordinal_in_words` ("twenty-first") work in every language. English only: `roughly` ("a few") and `roughly("wolf")` ("a few wolves", "a couple of wolves", "no wolves"), `count("wolf")` ("3 wolves"), `count_in_words("wolf")` ("three wolves", 0 is "no wolves"), `time_ago` and `time_from_now` (the number is days: "three days ago", "tomorrow"), `verb("look")` ("looks" for 1, "look" otherwise). A number that is not whole stays in digits (`in_words` of 2.5 is "2.5") and an unset number or text renders as nothing, so rendering never throws.

A member on the wrong kind of slot is T040, a member of another language ("is" or `plural` in French, `topic` in English) is T041, a person form the language has no fixed word for is T042, and an unknown name suggests the closest valid one:

```
{hero} is a person slot, but "plural" only works on text slots. Valid here: name, subject, object, ..., cap, upper, lower, owner, verb("word")
```

## Error codes

Errors stop the template. Warnings (W) let it load.

| Code | Meaning |
| --- | --- |
| T001 | unmatched `}` |
| T002 | unmatched `]` |
| T003 | `{` is never closed |
| T004 | `[` is never closed |
| T005 | unknown slot (with a suggestion) |
| T006 | unknown property or transform (with a suggestion) |
| T007 | malformed slot, such as `{}`, `{name.}` or `{end foo}` |
| T008 | wrong number of transform arguments (`verb` without a verb, `plural(a, b)`) |
| T009 | bad transform argument, including a `plural` count that is not a number slot or whole number and a `verb` or `count` word that is not a quoted word or text slot |
| T010 | a flag used as text |
| T012 | empty option in a choice |
| T013 | an optional with no slot inside |
| T014 | `{else}` or `{else if}` without `{if}` |
| T015 | `{end}` without `{if}` |
| T016 | `{if}` without `{end}` |
| T017 | `{else}` or `{else if}` after `{else}` |
| T018 (W) | empty `{if}` or `{else}` body |
| T019 | malformed condition |
| T020 | a comparison that does not fit the slot type |
| T021 | a one-of value that is not declared (with a suggestion) |
| T022 | a reserved word used as a slot name |
| T023 | unknown snippet (with a suggestion) |
| T024 | snippets that include each other in a cycle |
| T025 (W) | a schema slot no template uses (only reported when the library has no errors) |
| T026 (W) | the same condition twice in an if chain, so the later branch never runs |
| T027 (W) | `x and not x` (never true) or `x or not x` (always true) |
| T028 (W) | a number comparison that is always or never true given the declared min and max |
| T029 (W) | a number literal outside the declared min and max |
| T030 | `{>name}` in a template parsed without a library |
| T034 | nested more than 40 levels deep |
| T036 | a template uses a snippet that has errors |
| T037 | invalid template name |
| T038 | template name already added |
| T039 | snippets nested more than 64 levels deep, or expanding to more than 100000 parts |
| T040 | a property, transform or grammar member used on the wrong kind of slot (`{hero.plural}`, `{item.in_words}`, `{n.with_article}`), with the valid ones listed |
| T041 | a language-only member (English `plural`, `owner`, `verb`, `is`; Korean particles) in a template of another language, with the valid ones listed |
| T042 | a person form the template's language has no fixed word for (French `possessive`, Greek `possessive_alone`), with the valid ones listed |

## Render check codes

`TemplateCheck` renders every template with every combination of flags, one-of values, a person (not set, and `Sample` with she, he and they), number thresholds (min, max and each literal used, plus and minus 0.001), text samples (`Sample`, empty and each quoted value compared with) and choice options, then looks at the output. Beyond 4096 combinations per template it samples 4096 with a fixed seed.

| Code | Meaning |
| --- | --- |
| C001 | the template renders empty |
| C002 | a leftover `{ } [ ]` that no template text accounts for |
| C003 | a double space survived tidy |
| C004 | a space before a comma, a double comma or `, .` survived tidy |
| C005 | the output starts with a lowercase letter |
| C006 | a repeated word, such as "the the" |
| C007 | an `{if}`, `{else if}` or `{else}` branch no combination reaches (not reported when sampling) |
| C008 | a text slot that may be empty but is not inside `[ ]` (off by default; `--empty-slots` or `ReportEmptySlots`) |
| C009 | a noun member renders nothing because the noun lacks the Gender or Plural its language needs |
