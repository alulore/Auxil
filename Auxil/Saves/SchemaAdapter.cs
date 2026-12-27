using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Auxil.Saves;

/// <summary>
/// Keeps old JSON readable while your types change, such as a player's save from an earlier version of the game. It
/// writes a name and a version at the top of the JSON (<c>"schema": "my-game.save", "version": 2</c>) and runs a small
/// step for each version between the one in the file and the current one.
/// </summary>
/// <remarks>
/// JSON without a version counts as version 1, so files from before you used this still load. Steps change the JSON
/// itself, so you never have to keep old classes. Add every step when the adapter is made, from the oldest version up;
/// after that it can be used from several threads.
/// </remarks>
/// <example>
/// <code>
/// // Version 1 had "Gold". Version 2 calls it "Coins".
/// SchemaAdapter saves = new SchemaAdapter("my-game.save", current: 2).Step(1, 2, json =&gt;
/// {
///     json["Coins"] = json["Gold"]?.DeepClone();
///     json.Remove("Gold");
///
///     return json;
/// });
///
/// string text = saves.ToJson(state);
/// GameState back = saves.FromJson&lt;GameState&gt;(text);   // upgrades an old save first
/// </code>
/// </example>
[PublicAPI]
public sealed class SchemaAdapter
{
	private const string SCHEMA_KEY = "schema";
	private const string VERSION_KEY = "version";

	private readonly List<Func<JsonObject, JsonObject>> _steps = [];

	/// <summary>Creates an adapter without steps.</summary>
	/// <param name="name">The name of this kind of file, such as <c>my-game.save</c>. Not blank.</param>
	/// <param name="current">The version that is written now, at least 1.</param>
	/// <param name="oldest">The oldest version that can still be read. Raise it to drop old steps on purpose.</param>
	public SchemaAdapter(string name, int current, int oldest = 1)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		ArgumentOutOfRangeException.ThrowIfLessThan(oldest, 1);
		ArgumentOutOfRangeException.ThrowIfLessThan(current, oldest);

		Name = name;
		Current = current;
		Oldest = oldest;
	}

	/// <summary>The name of this kind of file.</summary>
	public string Name { get; }

	/// <summary>The version that is written now.</summary>
	public int Current { get; }

	/// <summary>The oldest version that can still be read.</summary>
	public int Oldest { get; }

	/// <summary>Adds the step that turns one version into the next.</summary>
	/// <param name="from">The version it reads: <see cref="Oldest" /> for the first step, then one more each time.</param>
	/// <param name="to">The version it makes: <paramref name="from" /> plus 1.</param>
	/// <param name="upgrade">Changes the object, which comes without its schema and version, and returns it or a new one.</param>
	/// <returns>This adapter, so that steps can be chained.</returns>
	/// <exception cref="ArgumentException">The step is out of order, there already, or goes past <see cref="Current" />.</exception>
	public SchemaAdapter Step(int from, int to, Func<JsonObject, JsonObject> upgrade)
	{
		ArgumentNullException.ThrowIfNull(upgrade);

		int next = Oldest + _steps.Count;

		if (next == Current)
		{
			throw new ArgumentException(
				$"'{Name}' already has every step up to version {Current}.",
				nameof(from)
			);
		}

		if (from != next || to != next + 1)
		{
			throw new ArgumentException(
				$"The next step of '{Name}' goes from version {next} to {next + 1}, not from {from} to {to}.",
				nameof(from)
			);
		}

		_steps.Add(upgrade);

		return this;
	}

	/// <summary>Writes a value as JSON with the name and the current version at the top.</summary>
	/// <param name="value">The value, which must become a JSON object.</param>
	/// <param name="options">How to write it, or null for the defaults.</param>
	/// <typeparam name="T">The type of the value.</typeparam>
	/// <exception cref="ArgumentException">The value is not a JSON object, or has a <c>schema</c> or <c>version</c> of its own.</exception>
	public string ToJson<T>(T value, JsonSerializerOptions? options = null)
	{
		if (JsonSerializer.SerializeToNode(value, options) is not JsonObject json)
		{
			throw new ArgumentException(
				$"A '{Name}' must be a JSON object, but {typeof(T).Name} is not written as one.",
				nameof(value)
			);
		}

		if (json.ContainsKey(SCHEMA_KEY) || json.ContainsKey(VERSION_KEY))
		{
			throw new ArgumentException(
				$"{typeof(T).Name} has a '{SCHEMA_KEY}' or '{VERSION_KEY}' of its own, which '{Name}' would overwrite.",
				nameof(value)
			);
		}

		Stamp(json);

		return json.ToJsonString(options);
	}

	/// <summary>Reads a value from JSON of any version this adapter knows, after upgrading it.</summary>
	/// <param name="text">The JSON.</param>
	/// <param name="options">How to read it, or null for the defaults.</param>
	/// <typeparam name="T">The type of the value.</typeparam>
	/// <exception cref="JsonException">The text is not valid JSON, or does not fit the type.</exception>
	/// <exception cref="SchemaException">It is another kind of file, or a version that cannot be read.</exception>
	public T FromJson<T>(string text, JsonSerializerOptions? options = null)
	{
		JsonDocumentOptions reading = new()
		{
			AllowTrailingCommas = options?.AllowTrailingCommas ?? false,
			CommentHandling = options?.ReadCommentHandling ?? JsonCommentHandling.Disallow,
			MaxDepth = options?.MaxDepth ?? 0,
			AllowDuplicateProperties = false,
		};

		if (JsonNode.Parse(text, documentOptions: reading) is not JsonObject json)
		{
			throw new SchemaException(
				new SchemaProblem(SchemaCodes.NOT_AN_OBJECT, $"A '{Name}' must be a JSON object.")
			);
		}

		JsonObject upgraded = Upgrade(json).Json;
		RemoveStamp(upgraded);

		return upgraded.Deserialize<T>(options)
			?? throw new JsonException($"The '{Name}' was read as nothing.");
	}

	/// <summary>Turns an object of any version this adapter knows into the current one. The given object is not changed.</summary>
	/// <param name="json">The object.</param>
	/// <exception cref="SchemaException">It is another kind of file, or a version that cannot be read.</exception>
	public SchemaUpgrade Upgrade(JsonObject json) =>
		TryUpgrade(json, out SchemaUpgrade? result, out SchemaProblem? problem)
			? result
			: throw new SchemaException(problem);

	/// <summary>Like <see cref="Upgrade" />, but says what is wrong instead of throwing.</summary>
	/// <param name="json">The object. It is not changed.</param>
	/// <param name="result">The upgraded object, or null when it cannot be read.</param>
	/// <param name="problem">Why it cannot be read, or null when it can.</param>
	/// <returns>True if it was upgraded or was current already.</returns>
	public bool TryUpgrade(
		JsonObject json,
		[NotNullWhen(true)] out SchemaUpgrade? result,
		[NotNullWhen(false)] out SchemaProblem? problem
	)
	{
		ArgumentNullException.ThrowIfNull(json);
		ThrowIfStepsAreMissing();

		problem = CheckName(json) ?? CheckVersion(json, out _);
		result = null;

		if (problem is not null)
		{
			return false;
		}

		_ = CheckVersion(json, out int from);
		JsonObject upgraded = (JsonObject)json.DeepClone();
		RemoveStamp(upgraded);

		foreach (Func<JsonObject, JsonObject> step in _steps.Skip(from - Oldest))
		{
			upgraded = step(upgraded)
				?? throw new InvalidOperationException($"A step of '{Name}' returned null.");
		}

		Stamp(upgraded);
		result = new SchemaUpgrade(upgraded, from);

		return true;
	}

	/// <summary>Writes the name and the current version at the top of an object, in place of what was there.</summary>
	/// <param name="json">The object to change.</param>
	public void Stamp(JsonObject json)
	{
		ArgumentNullException.ThrowIfNull(json);

		RemoveStamp(json);
		json.Insert(0, SCHEMA_KEY, Name);
		json.Insert(1, VERSION_KEY, Current);
	}

	private static void RemoveStamp(JsonObject json)
	{
		json.Remove(SCHEMA_KEY);
		json.Remove(VERSION_KEY);
	}

	private SchemaProblem? CheckName(JsonObject json)
	{
		if (!json.TryGetPropertyValue(SCHEMA_KEY, out JsonNode? schema))
		{
			return null;
		}

		if (schema is not JsonValue value || !value.TryGetValue(out string? name))
		{
			return new SchemaProblem(
				SchemaCodes.BAD_STAMP,
				$"The schema of a '{Name}' must be text, but it is {Shown(schema)}."
			);
		}

		return name == Name
			? null
			: new SchemaProblem(
				SchemaCodes.WRONG_SCHEMA,
				$"This is a '{name}', but a '{Name}' is expected."
			);
	}

	private SchemaProblem? CheckVersion(JsonObject json, out int version)
	{
		version = 1;

		if (
			json.TryGetPropertyValue(VERSION_KEY, out JsonNode? node)
			&& (node is not JsonValue value || !value.TryGetValue(out version) || version < 1)
		)
		{
			return new SchemaProblem(
				SchemaCodes.BAD_STAMP,
				$"The version of a '{Name}' must be a whole number of 1 or more, but it is {Shown(node)}."
			);
		}

		if (version > Current)
		{
			return new SchemaProblem(
				SchemaCodes.TOO_NEW,
				$"This '{Name}' is version {version}, but only versions up to {Current} are known. Something newer wrote it."
			);
		}

		return version < Oldest
			? new SchemaProblem(
				SchemaCodes.TOO_OLD,
				$"This '{Name}' is version {version}, but the oldest that can still be read is {Oldest}."
			)
			: null;
	}

	private static string Shown(JsonNode? node) => node?.ToJsonString() ?? "null";

	private void ThrowIfStepsAreMissing()
	{
		int reached = Oldest + _steps.Count;

		if (reached != Current)
		{
			throw new InvalidOperationException(
				$"'{Name}' is at version {Current}, but its steps stop at version {reached}. Add the step from {reached} to {reached + 1}."
			);
		}
	}
}
