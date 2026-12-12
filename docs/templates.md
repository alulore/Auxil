# Templates

Text templates with slots, choices, optional parts, conditions and grammar, checked when you load them instead of when you render them. Use it for notifications, emails, UI messages and any text that has to read correctly for different numbers and people. The code lives in `Auxil.Templates`, and the grammar comes from [Language](language.md).

The flow has four steps. Declare the names a template may use in a `TemplateSchema`, add templates to a `TemplateLibrary`, call `Validate` and `TemplateCheck.Run` once at load time, then render with `TemplateValues`.

## Schema, library and values

A `TemplateSchema` lists the slots (text, number, flag, one-of, person, noun) and any transforms and functions of your own. It is built once and shared. The default language is English; `new TemplateSchema(Languages.French)` picks another.

```csharp
using Auxil.Language;
using Auxil.Templates;

TemplateSchema schema = new TemplateSchema()
    .Person("user")
    .Text("order")
    .Number("count", 0)
    .Flag("urgent")
    .OneOf("plan", "free", "pro");

TemplateLibrary library = new(schema);
library.Add("ready", "{count.count_in_words(\"file\")} {count.verb(\"be\")} ready for {user}.");
library.Add("shipped", "{user.subject} {user.verb(\"have\")} shipped {order.with_article} to {user.possessive} address.");

IReadOnlyList<TemplateError> errors = library.Validate();
errors.Count; // 0
```

`TemplateValues` holds the values for one render. Every `Set` is checked against the schema as you make it: an unknown name, a value of the wrong type or a number out of range throws `ArgumentException` straight away. Reuse one instance by setting new values, and give each thread its own.

```csharp
TemplateValues values = new TemplateValues(schema)
    .Person("user", "Maren", Languages.English.Pronouns.She)
    .Set("order", "umbrella")
    .Set("count", 3)
    .Set("urgent", false)
    .Set("plan", "pro");

library.Get("ready").Render(values);     // "Three files are ready for Maren."
library.Get("shipped").Render(values);   // "She has shipped an umbrella to her address."

values.Set("count", 1).Person("user", "Sam", Languages.English.Pronouns.They);
library.Get("ready").Render(values);     // "One file is ready for Sam."
library.Get("shipped").Render(values);   // "They have shipped an umbrella to their address."
```

The verbs and possessives follow the pronouns, and the number agrees with its noun. The first letter of every sentence is capitalised by default (see [Tidy](#tidying-the-output)).

`values.Clear()` forgets every value. A template can only be rendered with values made for its own schema; otherwise `Render` throws `ArgumentException`.

## Template syntax

| Syntax | Meaning |
| --- | --- |
| `{name}` | A slot. |
| `{name.member}` | A property, a transform, a grammar member or a person form. Members chain: `{name.upper.shout}`. |
| `{Hello\|Hi}` | A choice: one option, picked when you render with dice or bags. Options may hold slots, optionals and other choices. |
| `[ {user}]` | An optional part. It is left out when a slot inside it is empty. |
| `{if urgent}...{else if plan == "pro"}...{else}...{end}` | A condition. It uses the same engine as [Conditions](conditions.md). |
| `{>name}` | Inserts another template of the library. |
| `{{` `}}` `[[` `]]` | A literal `{`, `}`, `[` or `]`. |

```csharp
library.Add("greeting", "{Hello|Hi}[ {user}]. {if urgent}Your order needs attention.{else if plan == \"pro\"}Thanks for being a pro member.{else}Your order is on its way.{end}");
library.Add("footer", "Reply to this email if {user.subject} {user.verb(\"need\")} help.");
library.Add("mail", "{>greeting} {>footer}");
```

A template can use any function declared with `schema.Function(...)` in an `{if}`, and `in [...]`, as described in [Conditions](conditions.md).

## Choices and variants

A template with a choice cannot be rendered without dice. `Render(values, dice)` picks each option at random from a seeded [`Dice`](randomness.md), so the same seed gives the same text. `Render(values, bags)` uses a `BagSet<string, int>` instead: every option is used once before any repeats, keyed by the template name and the choice number.

```csharp
Dice dice = new(new Seed(7));
Template greeting = library.Get("greeting");

greeting.Render(values, dice);  // "Hello Sam. Thanks for being a pro member."
greeting.Render(values, dice);  // "Hello Sam. Thanks for being a pro member."
greeting.Render(values, dice);  // "Hi Sam. Thanks for being a pro member."
greeting.Render(values, dice);  // "Hi Sam. Thanks for being a pro member."
greeting.ChoiceCount;           // 1

BagSet<string, int> bags = new(new Seed(7));
greeting.Render(values, bags);  // "Hi Sam. Thanks for being a pro member."
greeting.Render(values, bags);  // "Hello Sam. Thanks for being a pro member."
greeting.Render(values, bags);  // "Hi Sam. Thanks for being a pro member."
greeting.Render(values, bags);  // "Hello Sam. Thanks for being a pro member."

greeting.Render(values);        // throws InvalidOperationException:
// This template has choices. Use Render(values, dice) or Render(values, bags).
```

Snippets are inserted before the template is compiled, so a choice in `{>greeting}` also counts for `mail`.

```csharp
values.Set("plan", "free");
library.Get("mail").Render(values, new Dice(new Seed(1)));
// "Hi Sam. Your order is on its way. Reply to this email if they need help."
values.Set("urgent", true);
library.Get("mail").Render(values, new Dice(new Seed(1)));
// "Hi Sam. Your order needs attention. Reply to this email if they need help."
```

## Every error at load time

`library.Add` never throws. Mistakes are collected, and `Validate()` also resolves snippets, finds unknown names and cycles, and warns about schema slots that no template uses. Each error has a stable code, a line and a column, and a suggestion where one helps.

```csharp
TemplateLibrary bad = new(schema);
bad.Add("one", "Hello {usr}, you have {count.in_wrds} items{if urgent}");
bad.Add("two", "{>missing} {order.with_article");

foreach (TemplateError error in bad.Validate())
{
    Console.WriteLine(error);
}
// one:1:8: error T005: unknown slot {usr}. Did you mean {user}?
// one:1:29: error T006: {count} has no property or transform "in_wrds". Did you mean "in_words"?
// one:1:44: warning T018: the body of {if urgent} is empty
// one:1:55: error T016: missing {end} for {if} at line 1
// two:1:12: error T003: missing } for the { at line 1
```

`library.Get(name)` validates first. For a template with errors it throws `TemplateException`, whose `Errors` holds every problem of that template. For an unknown name it throws `KeyNotFoundException` with a suggestion.

```csharp
bad.Get("one");   // TemplateException with 4 errors
bad.Get("on");    // KeyNotFoundException: The library has no template on. Did you mean one?
```

To parse one template without a library, use `Template.Parse(text, schema, source)`, which throws `TemplateException`, or `Template.TryParse`, which returns false and every error:

```csharp
Template.Parse("Order {order is ready.", schema, "order-ready");
// throws TemplateException: order-ready:1:7: error T003: missing } for the { at line 1

bool ok = Template.TryParse("Order {ordr}", schema, out Template? template, out IReadOnlyList<TemplateError> errs);
// ok is false, template is null; errs[0] is
// template:1:8: error T005: unknown slot {ordr}. Did you mean {order}?
```

Warnings do not stop a template from parsing. `Template.Warnings` lists them, for example `{else if urgent}` repeating an earlier condition.

## Rendering every input with TemplateCheck

`TemplateCheck.Run(library)` renders every template with every important combination of inputs (each flag value, each one-of value, number limits, each choice option, text empty and filled) and lints the output. It finds mistakes that only show for some inputs. Templates with errors are skipped. It returns one `TemplateCheckIssue` per template, code and message, with the first input that caused it and a count.

```csharp
TemplateLibrary lint = new(schema);
lint.Add("banner", "{if urgent}Order shipped{end}");
lint.Add("repeat", "Your {order} {order} has left.");
lint.Add("fine", "Your {order} has left.");

foreach (TemplateCheckIssue issue in TemplateCheck.Run(lint))
{
    Console.WriteLine(issue);
}
// banner: C001: the template renders empty [input: urgent=false] [output: ""] (1x)
// repeat: C006: the word "sample" is repeated [input: order="Sample"] [output: "Your Sample Sample has left."] (1x)
```

The codes are C001 renders empty, C002 leftover bracket, C003 double space, C004 odd comma spacing, C005 starts with a lower-case letter, C006 repeated word, C007 a branch no input reaches, C008 a text slot that may be empty outside an optional part (off by default) and C009 a noun that lacks the gender or plural its language needs. `TemplateCheckOptions` sets `MaxCombinations` (4096 by default; beyond it the combinations are sampled with a fixed seed and C007 is not reported), `Seed`, `SampleText` and `ReportEmptySlots`.

```csharp
TemplateCheck.Run(library, new TemplateCheckOptions { ReportEmptySlots = true });
```

## Grammar members

Grammar members are available on slots without declaring them. They use the schema's language.

```csharp
TemplateSchema nums = new TemplateSchema().Number("n", 0).Text("thing").Person("who");
// n = 21, thing = "invoice", who = Sam (They)
```

| Template | Output |
| --- | --- |
| `{n.in_words}` | `Twenty-one` |
| `{n.ordinal}` | `21st` |
| `{n.ordinal_in_words}` | `Twenty-first` |
| `{n.count("invoice")}` | `21 invoices` |
| `{n.count_in_words("invoice")}` | `Twenty-one invoices` |
| `{n.roughly("invoice")}` | `Dozens of invoices` |
| `{days.time_ago}`, `{days.time_from_now}` | `three days ago`, `in three days` (a number of days; days = 3) |
| `{thing.plural}` | `Invoices` |
| `{thing.with_article}` | `An invoice` |
| `{thing.cap}`, `{thing.upper}` | `Invoice`, `INVOICE` |
| `{thing.title_case}` | `Invoice` |
| `{who.owner}` | `Sam's` |
| `{who.subject}`, `{who.object}`, `{who.reflexive}` | `They`, `Them`, `Themselves` |
| `{who.possessive}`, `{who.possessive_alone}` | `Their`, `Theirs` |
| `{who.is}`, `{who.was}`, `{who.has}` | `Are`, `Were`, `Have` |
| `{who.verb("go")}` | `Go` |

These outputs start with a capital letter because the template is one sentence and the default tidy capitalises it. `{n.verb("be")}` on a number slot picks "is" for one and "are" for any other count.

`plural(count)` takes a number slot: `{thing.plural(n)}`. `{count.count("file")}` and `{count.count_in_words("file")}` write "no files" for zero in words.

A number that is not whole, such as 1234.5, is written as digits by `in_words`.

## Persons

A person slot holds a name and pronouns. In an English schema the pronouns are a `PronounSet`, from `Languages.English.Pronouns` (`He`, `She`, `They`, `It`, or `Custom(...)`). In a schema of another language they are the `PronounForms` of that language, for example `Languages.French.Pronouns.She`. Giving the wrong kind throws `ArgumentException`.

`{user}` is the name. `{user.subject}`, `object`, `possessive`, `possessive_alone` and `reflexive` are the forms. English schemas also have `is`, `was`, `has`, `owner` ("Sam's") and `verb("look")`, which agrees with the pronoun: "looks" for she and "look" for they. A form that a language does not have as one word, such as the French possessive, is a parse error. `{user.possessive_of(item)}` gives the possessive that agrees with a noun slot, in English, French and German: "Her file" in English, "Sa ville" for a feminine French noun and "Ses villes" with a count of 2 (`possessive_of(item, n)`).

## Nouns and other languages

A noun slot holds a [`Noun`](language.md#noun) with the facts its language needs. English, French and German support `{item.with_article}`, `{item.with_definite_article}` and `{item.plural(n)}`; `count` and `count_in_words` on a number slot take the noun slot and also work in Japanese and Chinese. The number members (`in_words`, `ordinal`, `ordinal_in_words`) work in every language.

```csharp
TemplateSchema fr = new TemplateSchema(Languages.French).Noun("item").Number("n", 0).Person("who");
TemplateValues fv = new TemplateValues(fr)
    .Noun("item", new Noun("fichier", Gender.Masculine, Plural: "fichiers"))
    .Set("n", 3)
    .Person("who", "Léa", Languages.French.Pronouns.She);
```

| Template | Output |
| --- | --- |
| `{item.with_article}` | `Un fichier` |
| `{item.with_definite_article}` | `Le fichier` |
| `{n.count(item)}` | `3 fichiers` |
| `{n.count_in_words(item)}` | `Trois fichiers` |
| `{n.ordinal_in_words}` | `Troisième` |
| `{who.subject}` | `Elle` |

A noun without the gender or plural its language needs renders as nothing for that member, and `TemplateCheck` reports it as C009.

## Your own transforms and functions

A transform changes the text of a slot. It takes the value and the arguments written in the template. A null result counts as empty text; an exception it throws is not caught and reaches the caller of `Render`. A function is a condition function, as in [Conditions](conditions.md).

```csharp
TemplateSchema custom = new TemplateSchema()
    .Text("name")
    .Transform("shout", (value, _) => value.ToUpperInvariant() + "!")
    .Transform("wrap", 1, (value, args) => args[0] + value + args[0])
    .Function("is_vip", (v, _) => v.GetText("name") == "Sam");
TemplateValues cv = new TemplateValues(custom).Set("name", "Sam");

Template.Parse("{name.shout} {name.wrap(\"*\")} {if is_vip()}VIP{else}regular{end}", custom).Render(cv);
// "SAM! *Sam* VIP"
```

The names `cap`, `upper` and `lower` are always declared, and a transform cannot reuse the name of a grammar member or of a property.

## A schema from JSON

`TemplateSchema.FromJson` reads a schema from JSON, so that a tool or a translator can describe the slots. Types are `text` (with optional `properties`), `flag`, `number` (with `min` and `max`), `oneOf` (with `values`), `person` and `noun`. A top-level `"language"` sets the language. Only the built-in and grammar transforms are available. It throws `JsonException` for bad JSON or an invalid schema.

```csharp
TemplateSchema fromJson = TemplateSchema.FromJson("""
{
  "language": "fr",
  "slots": [
    { "name": "who", "type": "person" },
    { "name": "count", "type": "number", "min": 0 },
    { "name": "paid", "type": "flag" },
    { "name": "plan", "type": "oneOf", "values": ["free", "pro"] },
    { "name": "note", "type": "text", "properties": ["short"] },
    { "name": "item", "type": "noun" }
  ]
}
""");

fromJson.Language.Name; // "French"
```

## Tidying the output

Rendered text is tidied by default: repeated spaces collapse, the space before `, . ! ? ; :` goes, repeated commas collapse, brackets and quotes are closed up, the ends are trimmed and the first letter of every sentence is capitalised with the language's rules. `schema.WithTidy(...)` turns individual clean-ups off, and `TemplateTidy.None` turns all of them off. A template can also change its own `Tidy` property.

```csharp
TemplateSchema raw = new TemplateSchema().Text("a").WithTidy(TemplateTidy.None);
TemplateSchema tidy = new TemplateSchema().Text("a");

Template.Parse("  hello ,  {a} . second one", raw).Render(new TemplateValues(raw).Set("a", "x"));
// "  hello ,  x . second one"
Template.Parse("  hello ,  {a} . second one", tidy).Render(new TemplateValues(tidy).Set("a", "x"));
// "Hello, x. Second one"

Template.Parse("Use {{braces}} and [[brackets]].", tidy).Render(new TemplateValues(tidy));
// "Use {braces} and [brackets]."
```
