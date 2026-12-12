# JSON

Small helpers around `System.Text.Json` for the jobs that come up often: reading JSON that may be one item or a list, and pulling a value out of a JSON tree by path. `Json` lives in `Auxil.Utilities`. The node helper `Get<T>` lives in `Auxil.Extensions`.

## Serialize and deserialize

`Json.Serialize` writes indented JSON by default. `Json.Deserialize<T>` reads it back. Both take an optional `JsonSerializerOptions` that replaces the defaults, for example to ignore the case of property names.

```csharp
using Auxil.Utilities;

public record User(string Name, int Age);

string json = Json.Serialize(new User("Maren", 31));
// {
//   "Name": "Maren",
//   "Age": 31
// }

User? user = Json.Deserialize<User>(json);                  // User { Name = Maren, Age = 31 }

JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };
User? lower = Json.Deserialize<User>("""{"name":"Ada","age":36}""", options);
                                                            // User { Name = Ada, Age = 36 }
```

## One value or a list

`Json.DeserializeSingleOrList<T>` is for input where a single item and an array of items both count as valid, such as a config file or an API that returns an object when there is one result. It always gives a `List<T>`. A single value becomes a list of one item. `null` entries are dropped, and the text `null` gives an empty list. Empty or white-space text also gives an empty list.

```csharp
List<int> one = Json.DeserializeSingleOrList<int>("5");                  // [5]
List<int> many = Json.DeserializeSingleOrList<int>("[1, null, 3]");      // [1, 3]
List<int> none = Json.DeserializeSingleOrList<int>("null");              // [] (Count 0)

List<User> users = Json.DeserializeSingleOrList<User>("""{"Name":"Ada","Age":36}""");
                                                                         // one User
```

It throws `JsonException` when the text is not valid JSON or a value cannot be read as `T`:

```csharp
try { Json.DeserializeSingleOrList<int>("\"x\""); }
catch (JsonException) { /* the string "x" is not an int */ }
```

## Read a value by path

`Get<T>` is an extension on `JsonNode?`. It follows a dot-separated path through objects and returns the value, or a default you supply when the path is missing or the value cannot be converted. It never throws for a missing path, and a `null` node is fine.

```csharp
using Auxil.Extensions;

JsonNode? node = JsonNode.Parse("""{"user":{"name":"Ada","age":36,"admin":"true","score":"1.5"}}""");

string? name = node.Get<string>("user.name");     // "Ada"
int age = node.Get<int>("user.age");              // 36
bool admin = node.Get<bool>("user.admin");        // True
double score = node.Get<double>("user.score");    // 1.5
int missing = node.Get("user.height", -1);        // -1
```

Some details:

- Text is converted to `bool`, `int` and `double` when the node holds a string, using the invariant culture. `"1.5"` reads as 1.5 whatever the machine's culture.
- A number reads as any number type that can hold it, so `Get<double>("user.age")` gives 36. A fractional number read as `int` gives the default.
- A value that cannot be converted gives the default: `node.Get<int>("user.name", 7)` is 7.
- An empty path reads the node itself.
- `Get<T>` reads single values only. Asking for a `JsonObject` or an array gives the default.

```csharp
JsonNode? nothing = null;
string text = nothing.Get("a.b", "fallback");     // "fallback"
```
