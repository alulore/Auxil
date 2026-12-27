# Formulas

Calculations written as text, such as `10 + level * 2`, parsed and checked once and then worked out as often as you like. Use it when numbers come from data files that you want to tune without changing code, and you want mistakes found at load time. The code lives in `Auxil.Formulas`. For rules that are true or false, see [Conditions](conditions.md).

A `FormulaSchema` declares the names a formula may use. `Formula.Parse` turns text into a `Formula` and checks it. A `FormulaValues` holds the numbers for one calculation.

```csharp
using Auxil.Formulas;

FormulaSchema schema = new FormulaSchema().Number("level", min: 1).Number("strength");
Formula damage = Formula.Parse("10 + level * 2", schema, "sword.json");

FormulaValues values = new FormulaValues(schema).Set("level", 5).Set("strength", 14);
damage.Value(values);          // 20
values.Set("level", 6);
damage.Value(values);          // 22
```

A `Formula` never changes, so one instance can be used from many threads, each with its own `FormulaValues`. The same numbers give the same result on every machine.

## Syntax

- Numbers such as `3` and `0.5`, declared names, brackets, and a minus in front, as in `-level`.
- `+`, `-`, `*` and `/`. `*` and `/` go before `+` and `-`, and otherwise it reads from left to right.
- Function calls. These are built in:

| Function | Result |
| --- | --- |
| `min(a, b, ...)`, `max(a, b, ...)` | The smallest or largest of two or more numbers. |
| `clamp(value, low, high)` | The value, kept between `low` and `high`. |
| `round(a)` | The nearest whole number. Halves go away from 0: 2.5 is 3 and -2.5 is -3. |
| `floor(a)`, `ceil(a)` | The whole number below or above. |
| `abs(a)` | The number without its minus. |
| `sqrt(a)`, `pow(base, exponent)` | The square root, and a power. |

Declare your own with the number of arguments:

```csharp
FormulaSchema shop = new FormulaSchema()
    .Number("level")
    .Function("bulk_price", 2, args => args[0] * args[1] * 0.9);

Formula.Parse("bulk_price(level, 20)", shop).Value(new FormulaValues(shop).Set("level", 5));   // 90
```

A function must not throw. Its name cannot be a declared number, a reserved word or a built-in function.

## Mistakes in the text

`Formula.Parse` throws a `FormulaException` whose `Errors` list the problems. `Formula.TryParse` returns false with the errors instead. Every unknown name and wrong call is reported in one go. A syntax error stops parsing, so only the first one is.

```csharp
Formula.TryParse("levle + strenght", schema, out _, out IReadOnlyList<FormulaError> errors, "sword.json");
// sword.json:1: error F002: unknown name levle. Did you mean level?
// sword.json:9: error F002: unknown name strenght. Did you mean strength?
```

The number after the name is the column in the formula, counted from 1. `FormulaError.Position` counts from 0.

| Code | Meaning |
| --- | --- |
| F001 | Syntax: unexpected, incomplete or empty text. |
| F002 | A name the schema does not have. |
| F003 | An unknown function. |
| F004 | A function with the wrong number of arguments, or without brackets. |
| F005 | More than 500 parts, or brackets nested more than 24 levels deep. |
| F006 | A division by a plain 0. |

## Mistakes in the numbers

`FormulaValues.Set` throws for a name the schema does not have and for a number outside its range. `Value` throws an `ArgumentException` when a number the formula reads is not set, and an `ArithmeticException` when the result is not a finite number, such as after dividing by 0:

```csharp
Formula ratio = Formula.Parse("strength / (level - 5)", schema);
values.Set("level", 5);
ratio.TryValue(values, out double result);   // false, and result is 0
ratio.Value(values);
// ArithmeticException: strength / (level - 5) has no finite result with strength = 14, level = 5.
```

## Normal form and names

`ToString()` writes the formula with the same spacing every time, and with brackets only where they are needed. `Names` lists the numbers it reads, once each, so you can tell what it depends on.

```csharp
Formula tidy = Formula.Parse("((level))*2+strength", schema);
tidy.ToString();                   // level * 2 + strength
string.Join(", ", tidy.Names);     // level, strength
```

## With a layered value

A formula can work out the amount that a [`LayeredValue`](collections.md#layeredvalue) adds:

```csharp
LayeredValue<string> speed = new(10);
speed.Add("blessing", damage.Value(values), endsAt: currentTime + 20);
```
