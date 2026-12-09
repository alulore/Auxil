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
	"slots": [
		{ "name": "name", "type": "text" },
		{ "name": "target", "type": "text", "properties": ["obj", "poss"] },
		{ "name": "tired", "type": "flag" },
		{ "name": "mood", "type": "number", "min": 0, "max": 1 },
		{ "name": "tie", "type": "oneOf", "values": ["none", "friend", "lover"] }
	]
}
```

- `type` is `text`, `flag`, `number` or `oneOf`. `properties` is only for `text`, `min` and `max` (both optional) only for `number`, and `values` (at least one) only for `oneOf`. Any other key is an error.
- Only the built-in transforms `cap`, `upper` and `lower` exist in JSON schemas. Transforms with code (`TemplateSchema.Transform`) need the C# API.
- `TemplateSchema.FromJson` throws `JsonException` for bad JSON or an invalid schema, and `ArgumentException` for name clashes such as a duplicate slot or a reserved word.

## Templates JSON

An object of `"name": "text"`. A name starts with a letter or `_` and may contain letters, digits, `_`, `.` and `-`. `{>name}` inserts another template.

## Template syntax

| Syntax | Meaning |
| --- | --- |
| `{name}`, `{name.prop}`, `{name.prop.cap}` | a slot, a property of it, then transforms |
| `{name.transform(arg)}` | a transform with arguments: a slot name, a number or `"quoted text"` |
| `{Grand\|Lovely\|Fine}` | a choice; options may hold slots, optionals and other choices |
| `[ and {name}]` | shown only when every slot inside, nested ones too, has a value |
| `{if expr}..{else if expr}..{else}..{end}` | conditions, nestable |
| `{>name}` | inserts the named template from the library |
| `{{` `}}` `[[` `]]` | a literal `{` `}` `[` `]` |

Expressions: flags, `==` `!=` `<` `<=` `>` `>=` on numbers (against a number or another number slot), `==` and `!=` on text and one-of slots, `and`, `or`, `not`, brackets, `true`, `false`. Precedence is `not`, then comparison, then `and`, then `or`. `not` applies to the next flag, bracket or `not`, so write `not (mood > 0.5)`.

Quoted transform arguments are opaque: `{name.suffix("a|b")}` and `{name.suffix("}")}` are slots, not a choice or a broken tag.

Two rules about the escapes: `{{` and `}}` only mean a literal brace outside every `{ }` group, and `]]` only means a literal bracket outside every `[ ]` group. Inside a choice or an optional, a single `}` or `]` always closes. To start a choice option with a slot write a space, as in `{ {name}|you}`.

Rendered text is tidied: repeated spaces collapse, there is no space before `, . ! ? ; :` or inside brackets and quotes, `,,` and `, .` collapse, the ends are trimmed and the first letter is capitalised.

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
| T008 | wrong number of transform arguments |
| T009 | bad transform argument |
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

## Render check codes

`TemplateCheck` renders every template with every combination of flags, one-of values, number thresholds (min, max and each literal used, plus and minus 0.001), text samples (`Sample`, empty and each quoted value compared with) and choice options, then looks at the output. Beyond 4096 combinations per template it samples 4096 with a fixed seed.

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
