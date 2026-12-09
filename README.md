# Auxil

Auxil is a .NET utility library for shared application code. It collects the
small pieces that are useful across projects, including extension methods,
common result and version types, text and JSON helpers, process execution,
file watching, code generation, and grid pathfinding.

The library targets .NET 11. Its API is made up of ordinary
types and extension members, so projects can use the parts they need without
adopting a framework or a particular application structure.

## Example

```csharp
using Auxil.Extensions;
using Auxil.Language;

string title = "hello world".ToPascalCase();
int wordCount = Languages.English.CountWords("hello world");
```

### Randomness

```csharp
using Auxil.Randomness;

Seed seed = Seed.From("Porthkennack").At("maren", "storm", 12);
int damage = seed.Range(1, 7);          // same result on every platform
Dice dice = seed.Dice();                // a stream of rolls
double height = dice.Bell(170, 8);      // bell curve, never beyond 6 spreads
ShuffleBag<string> lines = new(["Hello", "Hi", "Hey"], dice);  // no repeats until all are used
FairChance crit = new(0.1, dice);       // 10% overall, but long dry spells cannot happen
string line = lines.Next(); bool hit = crit.Roll();
```

`StableHash` keys a roll to a thing without keeping a `Dice`:

```csharp
ulong mood = StableHash.Of(seed.Value, "maren", "mood", 12);  // 12231417836353257660 on every machine
double unit = StableHash.ToUnit(mood);  // 0.6630664895376075, always below 1
string id = StableHash.ToShortId(mood);  // "n6zbkd", no i, l, o or u
```

### Collections

```csharp
using Auxil.Collections;

RecentList<string> said = new(3);                  // remembers the last 3, newest first
said.Add("Hello"); said.Add("Hi"); said.Add("Hey"); said.Add("Hello");   // Hello moves to the front
double fresh = said.Freshness("Hey");              // 0.667: 1 for the newest, 0 if forgotten

Cooldowns<string> story = new();
story.Start("maren-lighthouse", now: 10, duration: 3);                   // times are yours: days, seconds, turns
bool ready = story.IsReady("maren-lighthouse", 11.5);                    // false, 1.5 left

Charges potions = new(max: 3, rechargeTime: 1, now: 0);
potions.TryUse(0, 3);                              // all three used at day 0
int count = potions.Available(2.5);                // 2, and the next one is 0.5 days away
```

### Ids, timelines, tags and data files

```csharp
using Auxil.Collections;
using Auxil.Common;
using Auxil.Data;

Id<Npc> maren = Id<Npc>.Parse("maren");        // an Id<Npc> is not an Id<Place>: mixing them does not compile
maren.ToDisplayString();                       // "npc:maren"
maren.Hash;                                    // 3038709278392442549, StableHash of the key, for seeding
Id<Npc>.Problem("Maren");                      // "id 'Maren' must be lower case, such as 'maren'"

Timeline<string> timeline = new();
timeline.Add(8.0, "stall opens");
TimelineHandle storm = timeline.Add(12.0, "storm");
timeline.Add(8.0, "bell rings");               // same time: comes out in the order added
timeline.Cancel(storm);
timeline.TakeDue(9.0);                         // ["stall opens", "bell rings"]; timeline.NextTime is null

Tags<string> tags = Tags<string>.Unique();
tags.Add("guard"); tags.Add("armed");
TagQuery<string> onDuty = TagQuery.Create(all: ["guard"], none: ["asleep"]);   // build once, check often
onDuty.Matches(tags);                          // true
tags.Add("asleep");
onDuty.Matches(tags);                          // false

RegistryLoadResult<Npc> loaded = Registry<Npc>.Load("npcs");   // every .json file in the folder, one object or an array each
Console.WriteLine(loaded);                     // every problem at once, with file:line:column:
// unknown property 'hom' in npc in npcs/bad.json:2:20. Did you mean 'home'?
// id 'Ines' must be lower case, such as 'ines' in npcs/bad.json:3:11
// 'age' must be a whole number, but got "ten" in npcs/bad.json:4:25

Registry<Place> places = Registry<Place>.Load("places").Registry;   // null when there were errors
Registry<Npc> npcs = Registry<Npc>.Load("npcs").Registry;
places.Get(market).Name;                       // "Market"; an unknown id throws and suggests "inn" for "inm"
new RegistrySet(places, npcs).Validate();      // does every Id<Place> inside an NPC exist?
// unknown place 'markt' in npcs/maren.json:3:11. Did you mean 'market'?
```

### Curves

```csharp
using Auxil.Maths;

Curve grief = new(CurveShape.Smooth, (0, 1), (7, 1), (17, 0.6), (50, 0));
double sorrow = grief.At(12);                                // 0.836, eases down between day 7 and 17
double urgency = ScoreCurve.Logistic(0.6, 10).At(0.8);       // 0.881, a 0-1 utility score
double wobble = ExactMath.Sin(1.0);                          // same bits on every machine
```

### Noise

```csharp
using Auxil.Procedural;

Noise noise = new(Seed.From("Porthkennack"), frequency: 0.02);
double height = noise.Layered(x, y);          // -1 to 1, same on every platform
Cells regions = new(seed, cellSize: 64);      // Voronoi regions, with a stable Id each
IReadOnlyList<Vector2> trees = Scatter.Points(seed.Dice(), 500, 500, minDistance: 6);
```

### Templates

```csharp
using Auxil.Language;
using Auxil.Templates;

TemplateSchema schema = new TemplateSchema()     // English; pass Languages.French and so on for another language (then Person takes that language's PronounForms)
    .Person("target").Text("item").Number("wolves", 0).Flag("tired").Number("mood", 0, 1);
TemplateLibrary library = new(schema);
library.Add("greet", "{Hello|Hi}[ {target}]. {if tired}You look worn out.{else if mood > 0.7}You look great!{else}How are you?{end}");
library.Add("scene", "{target.subject} found {item.with_article} and {target.verb(\"keep\")} it. {wolves.count_in_words(\"wolf\")} {wolves.verb(\"howl\")} at {target.owner} door.");
library.Validate();                                    // every template error, at load time
IReadOnlyList<TemplateCheckIssue> issues = TemplateCheck.Run(library);   // renders every input combination

TemplateValues values = new TemplateValues(schema)
    .Person("target", "Maren", Languages.English.Pronouns.She)
    .Set("item", "old lantern").Set("wolves", 3).Set("tired", false).Set("mood", 0.8);
string line = library.Get("greet").Render(values, dice);   // e.g. "Hi Maren. You look great!"
string scene = library.Get("scene").Render(values);        // "She found an old lantern and keeps it. Three wolves howl at Maren's door."

values.Person("target", "Sam", Languages.English.Pronouns.They).Set("wolves", 1);
string again = library.Get("scene").Render(values);        // "They found an old lantern and keep it. One wolf howls at Sam's door."
```

### Conditions

```csharp
using Auxil.Conditions;

ConditionSchema schema = new ConditionSchema()
    .Flag("busy").Number("hunger", 0, 1).OneOf("tie", "none", "friend", "lover")
    .Function("knows", (values, args) => rumours.Contains(args[0].Text), ConditionArg.OneOf("rumour", "secret"));
Condition rule = Condition.Parse("hunger>0.6 and not busy and knows(rumour)", schema);   // every mistake found here, with suggestions
ConditionValues values = new ConditionValues(schema).Set("hunger", 0.7).Set("busy", false);
bool hungry = rule.Check(values);        // true; and/or stop at the first clause that decides
string normal = rule.ToString();         // "hunger > 0.6 and not busy and knows(rumour)"
// rule.Names: hunger, busy, knows.  Also: tie in [friend, lover], tie not in [friend, lover], gold in [1, 5]
// Condition.Parse("knowz(rumour)", schema) -> "condition:1: error R006: unknown function knowz. Did you mean knows?"
```

Template `{if}` conditions use the same engine, so `schema.Function(...)` and `in [...]` also work in `{if knows(rumour)}`.

### Language

The game supplies a noun's facts (gender, plural, counter); `Auxil.Language` does the grammar.

```csharp
using Auxil.Language;

Noun wolf = new("Wolf", Gender.Masculine, Plural: "Wölfe");
Noun cat = new("猫", Counter: "只");

Languages.German.WithArticle(wolf);                                  // der Wolf
Languages.German.Possessive(Languages.German.Pronouns.She, wolf, plural: true);  // ihre Wölfe
Languages.Korean.Direction("서울");                                   // 서울로
Languages.Russian.ByCount(5, new PluralForms { One = "волк", Few = "волка", Many = "волков", Other = "волка" });  // волков
Languages.Chinese.CountInWords(2, cat);                              // 两只猫
```

## Installation

Auxil is published on [nuget.org](https://www.nuget.org/packages/Auxil), so it
restores like any other package. No extra feed or token is needed:

```powershell
dotnet add package Auxil
```

## Development

Restore, build, and run the test suite with:

```bash
dotnet test Auxil.sln
```

## License

[MIT License](https://github.com/alulore/Auxil/blob/production/LICENSE)

Language data comes from the [Unicode CLDR](https://cldr.unicode.org) and the [Unicode Character Database](https://www.unicode.org/ucd/), under the Unicode License v3. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
