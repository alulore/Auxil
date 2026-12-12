# Conditions

Rules written as text, such as `age >= 18 and not suspended and plan in [team, enterprise]`, parsed and checked once and then evaluated many times. Use it when rules come from configuration, content files or users, and you want mistakes found at load time with clear messages. The code lives in `Auxil.Conditions`. [Templates](templates.md) use the same engine for `{if}`.

A condition has three parts. A `ConditionSchema` declares the names a rule may use. `Condition.Parse` turns text into a `Condition` and checks it against the schema. A `ConditionValues` holds the values for one check.

## Schema, parse and check

The schema has flags, numbers (optionally limited to a range), text, one-of values and functions.

```csharp
using Auxil.Conditions;

HashSet<string> betaUsers = ["ana", "bo"];

ConditionSchema schema = new ConditionSchema()
    .Flag("is_admin").Flag("suspended")
    .Number("age", 0, 150)
    .Number("seats", 0)
    .OneOf("plan", "free", "team", "enterprise")
    .Text("country")
    .Function("in_beta", (values, args) => betaUsers.Contains(args[0].Text), ConditionArg.Text);

Condition rule = Condition.Parse(
    "age >= 18 and not suspended and (plan in [team, enterprise] or is_admin)",
    schema,
    "export-rule");

ConditionValues values = new ConditionValues(schema)
    .Set("age", 30).Set("suspended", false).Set("plan", "team").Set("is_admin", false);

rule.Check(values);              // true
values.Set("plan", "free");
rule.Check(values);              // false
values.Set("is_admin", true);
rule.Check(values);              // true
```

A `Condition` is immutable, so one instance can be checked from many threads, each with its own `ConditionValues`. `ConditionValues` is not thread-safe. Setting a value checks it at once: an unknown name, a value of the wrong type or a number outside its range throws `ArgumentException`. An unset number is NaN, which no comparison matches.

```csharp
values.Set("plan", "gold");  // "gold" is not a value of plan, which is one of: free, team, enterprise.
values.Set("age", 200);      // age must be a number from 0 to 150.
values.Set("agee", 20);      // The schema has no slot agee. Did you mean age?
values.Set("age", true);     // age is a number, not a flag.
```

## Syntax

- A flag on its own: `suspended`. `true` and `false` are allowed.
- Comparisons `==`, `!=`, `<`, `<=`, `>`, `>=`. A number slot compares with a number or another number slot. A text or one-of slot compares with quoted text or another slot with `==` and `!=` only.
- `in [a, b]` and `not in [a, b]`. A number slot takes numbers; a text or one-of slot takes bare or quoted values.
- Function calls such as `in_beta(country)`.
- `and`, `or`, `not` and brackets. The words are lower case. Precedence runs from `not`, to comparison, to `and`, to `or`.

`and` and `or` stop at the first clause that decides the result, so a function that is expensive to call runs only when it is needed.

```csharp
int calls = 0;
ConditionSchema schema2 = new ConditionSchema()
    .Flag("busy")
    .Function("expensive", (_, _) => { calls++; return true; });
ConditionValues values2 = new ConditionValues(schema2).Set("busy", true);

Condition.Parse("busy or expensive()", schema2).Check(values2);   // true; calls is 0
Condition.Parse("busy and expensive()", schema2).Check(values2);  // true; calls is 1
```

A one-of value in `==` must be quoted (`plan == "free"`), while in `in [...]` it may be bare.

```csharp
values.Set("country", "IE");
Condition.Parse("country in [\"UK\", \"IE\"]", schema).Check(values);  // true
Condition.Parse("age in [18, 21]", schema).Check(values);              // false: age is 30
Condition.Parse("plan == \"free\"", schema).Check(values);             // true
```

## Normal form and names

`ToString()` writes the condition in normal form, with the same spacing and quoting for every spelling. `Names` lists the slots and functions the condition reads, once each, in the order they first appear, so you can tell what a rule depends on.

```csharp
rule.ToString();
// age >= 18 and not suspended and (plan in ["team", "enterprise"] or is_admin)

string.Join(", ", rule.Names);   // age, suspended, plan, is_admin
```

## Functions

A function is declared with the kind of each argument: `ConditionArg.Flag`, `ConditionArg.Number`, `ConditionArg.Text` or `ConditionArg.OneOf("a", "b")`. It receives the values, so it can read any slot by name, and one `ConditionArgument` for each argument, with `Text`, `Number` and `Flag` properties. Read the one that fits the declared kind. A function must not throw. Its name cannot be a slot name or a reserved word.

```csharp
ConditionSchema accessSchema = new ConditionSchema()
    .Text("country")
    .Function("in_beta", (values, args) => betaUsers.Contains(args[0].Text), ConditionArg.Text);
```

Arguments are checked when the condition is parsed: the name, the count and the kind. After `values.Set("country", "ana")`, `in_beta(country)` is true.

## Errors with suggestions

`Condition.Parse` throws `ConditionException`, whose `Errors` list the problems, and `Condition.TryParse` returns false with the errors instead. Each `ConditionError` has a `Severity`, a stable `Code`, a message, the `Source` name you gave and a `Position` counted from 0. `ToString()` writes `source:column: error R004: message`, with the column counted from 1.

```csharp
foreach (string text in new[]
{
    "agee > 18 and suspendd",
    "plan == \"gold\"",
    "age > \"ten\"",
    "in_betta(\"ana\")",
    "in_beta(1, 2)",
    "age >",
    "age > 18 && !suspended",
    "",
})
{
    Condition.TryParse(text, schema, out _, out IReadOnlyList<ConditionError> errors, "rule");
    Console.WriteLine(errors[0]);
}
// rule:1: error R004: unknown slot agee. Did you mean age?
// rule:1: error R003: plan == "gold", but plan is one of: free, team, enterprise
// rule:1: error R002: age is a number; compare it with a number
// rule:1: error R006: unknown function in_betta. Did you mean in_beta?
// rule:1: error R007: function in_beta takes 1 argument but got 2
// rule:6: error R001: the condition is incomplete; a value or slot was expected
// rule:10: error R001: unexpected "&" in the condition
// rule:1: error R001: the condition is empty; write something like busy or hunger > 0.5
```

Parsing stops at the first error, so a text with two mistakes reports the first one. The codes are:

| Code | Meaning |
| --- | --- |
| R001 | Syntax: unexpected, incomplete or empty text. |
| R002 | A type does not fit, such as comparing a number with text. |
| R003 | A value that a one-of slot does not have. |
| R004 | An unknown slot. |
| R005 | Brackets nested too deeply. |
| R006 | An unknown function. |
| R007 | A function called with the wrong number or kind of arguments. |
| R008 | A comparison that is always true or never true because of the slot's range. |
| R009 | A number outside the slot's range. |
| R010 | A condition that is always true or can never be true. |

## Warnings

R008, R009 and R010 are warnings. They do not stop a condition from parsing, and `Condition.Warnings` lists them. Use `TryParse` to read them.

```csharp
foreach (string text in new[] { "age >= 0", "age > 200", "is_admin and not is_admin", "suspended or not suspended" })
{
    Condition.TryParse(text, schema, out _, out IReadOnlyList<ConditionError> warnings, "rule");
    Console.WriteLine(warnings[0]);
}
// rule:1: warning R008: age >= 0 is always true: age only goes from 0 to 150
// rule:1: warning R009: 200 is outside the range of age (0 to 150)
// rule:1: warning R010: this condition can never be true: it needs is_admin and not is_admin at once
// rule:1: warning R010: this condition is always true: it contains suspended or not suspended
```

## In templates

A template schema holds a condition schema for its `{if}` blocks. Slots of the template schema work in conditions, `in [...]` works, and so do functions declared with `TemplateSchema.Function`:

```csharp
TemplateLibrary library = new(new TemplateSchema().Text("plan"));
library.Add("note", "{if plan == \"team\"}Priority support is included.{else}Community support only.{end}");
```

See [Templates](templates.md).
