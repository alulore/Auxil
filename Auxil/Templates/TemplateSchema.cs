using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Auxil.Conditions;
using Auxil.Language;

namespace Auxil.Templates;

/// <summary>
/// The names a template may use: text slots with properties, flags, numbers, one-of values and
/// transforms. Build it once with the fluent methods, then share it between templates and values.
/// The transforms <c>cap</c>, <c>upper</c> and <c>lower</c> are always declared, and the grammar
/// transforms of the schema's <see cref="Language" /> (<c>with_article</c>, <c>plural</c>,
/// <c>in_words</c> and so on) need no declaration; their names cannot be used for a property or a transform of your own.
/// </summary>
[PublicAPI]
public sealed class TemplateSchema
{
	private readonly Dictionary<string, SlotInfo> _slots = [];
	private readonly List<SlotInfo> _slotList = [];
	private readonly Dictionary<string, TransformInfo> _transforms = [];
	private readonly List<TransformInfo> _transformList = [];
	private readonly HashSet<string> _propertyNames = [];

	/// <summary>Creates a schema that only knows the built-in transforms.</summary>
	/// <param name="language">The language of the templates parsed with this schema, English when null.</param>
	public TemplateSchema(ILanguage? language = null)
	{
		Language = language ?? Languages.English;
		AddTransform("cap", 0, static (value, _) => TemplateTransforms.Capitalize(value));
		AddTransform("upper", 0, static (value, _) => value.ToUpperInvariant());
		AddTransform("lower", 0, static (value, _) => value.ToLowerInvariant());
	}

	/// <summary>
	/// The language of every template parsed with this schema. It decides which grammar transforms a template may
	/// use: <c>in_words</c>, <c>ordinal</c> and <c>ordinal_in_words</c> work in every language; <c>count</c> and
	/// <c>count_in_words</c> in English, French, German, Japanese and Chinese; articles and plurals of noun slots and
	/// <c>possessive_of</c> in English, French and German; the particles in Korean; the rest only in English.
	/// </summary>
	public ILanguage Language { get; }

	/// <summary>The clean-ups applied to every template parsed with this schema.</summary>
	public TemplateTidy Tidy { get; private set; } = TemplateTidy.Default;

	internal ConditionSchema Conditions { get; } = new();

	internal IReadOnlyList<SlotInfo> SlotList => _slotList;

	internal IReadOnlyList<TransformInfo> TransformList => _transformList;

	internal int PropertyCount { get; private set; }

	/// <summary>
	/// Reads a schema from JSON: <c>{ "slots": [ { "name": "target", "type": "text", "properties":
	/// ["obj"] }, { "name": "tired", "type": "flag" }, { "name": "mood", "type": "number", "min": 0,
	/// "max": 1 }, { "name": "tie", "type": "oneOf", "values": ["none", "lover"] }, { "name": "hero", "type": "person" } ] }</c>.
	/// A top-level <c>"language": "fr"</c> sets the <see cref="Language" /> (English when missing). Only the
	/// built-in and grammar transforms are available. Throws <see cref="JsonException" /> for bad JSON or an invalid schema, and <see cref="ArgumentException" /> for a name clash.
	/// </summary>
	/// <param name="json">The schema text.</param>
	public static TemplateSchema FromJson(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		using JsonDocument document = JsonDocument.Parse(json);

		return TemplateSchemaJson.Read(document.RootElement);
	}

	/// <summary>Sets which clean-ups run on rendered text.</summary>
	/// <param name="tidy">The clean-ups.</param>
	public TemplateSchema WithTidy(TemplateTidy tidy)
	{
		ArgumentNullException.ThrowIfNull(tidy);

		Tidy = tidy;

		return this;
	}

	/// <summary>Declares a text slot, with optional properties such as <c>obj</c> for {name.obj}.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="properties">The property names.</param>
	public TemplateSchema Text(string name, params string[] properties)
	{
		ArgumentNullException.ThrowIfNull(properties);

		CheckSlotName(name);

		string[] copy = [.. properties];
		CheckProperties(name, copy);

		int[] ids = [.. copy.Select(_ => PropertyCount++)];

		foreach (string property in copy)
		{
			_propertyNames.Add(property);
		}

		return AddSlot(
			new SlotInfo(_slotList.Count, name, SlotKind.Text, copy, ids, null, null, [])
		);
	}

	/// <summary>
	/// Declares a person slot: a name with pronouns, set with <c>TemplateValues.Person</c>: a <see cref="PronounSet" />
	/// in an English schema and the <see cref="PronounForms" /> of the language otherwise. <c>{name}</c> is the name and
	/// <c>{name.subject}</c>, <c>object</c>, <c>possessive</c>, <c>possessive_alone</c> and <c>reflexive</c> are the pronoun
	/// forms (a form the language never has as one word, such as the French possessive, is a parse error). English
	/// schemas also have <c>is</c>, <c>was</c>, <c>has</c>, <c>{name.owner}</c> ("Maren's") and
	/// <c>{name.verb("look")}</c> ("looks" or "look", agreeing with the pronoun); Korean schemas have the particles
	/// such as <c>{name.topic}</c>.
	/// </summary>
	/// <param name="name">The slot name.</param>
	public TemplateSchema Person(string name)
	{
		CheckSlotName(name);

		return AddSlot(
			new SlotInfo(_slotList.Count, name, SlotKind.Person, [], [], null, null, [])
		);
	}

	/// <summary>
	/// Declares a noun slot: a <see cref="Noun" /> with its gender, plural and counter, set with
	/// <c>TemplateValues.Noun</c>. <c>{name}</c> is its text. English, French and German have
	/// <c>{name.with_article}</c> ("a wolf", "un loup", "ein Wolf"), <c>{name.with_definite_article}</c> and
	/// <c>{name.plural(count)}</c>; a noun without the Gender or Plural a language needs renders as nothing there and
	/// <c>TemplateCheck</c> reports it. A noun slot can be the argument of <c>count</c> and <c>count_in_words</c> on a
	/// number slot and of <c>possessive_of</c> on a person slot.
	/// </summary>
	/// <param name="name">The slot name.</param>
	public TemplateSchema Noun(string name)
	{
		CheckSlotName(name);

		return AddSlot(new SlotInfo(_slotList.Count, name, SlotKind.Noun, [], [], null, null, []));
	}

	/// <summary>Declares a true or false slot, used in conditions.</summary>
	/// <param name="name">The slot name.</param>
	public TemplateSchema Flag(string name)
	{
		CheckSlotName(name);

		return AddSlot(new SlotInfo(_slotList.Count, name, SlotKind.Flag, [], [], null, null, []));
	}

	/// <summary>Declares a number slot, optionally limited to a range.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="min">The smallest value, or null for no limit.</param>
	/// <param name="max">The largest value, or null for no limit.</param>
	public TemplateSchema Number(string name, double? min = null, double? max = null)
	{
		CheckSlotName(name);
		CheckLimit(name, min);
		CheckLimit(name, max);

		if (min > max)
		{
			throw new ArgumentException(
				$"{name}: the minimum {min} is above the maximum {max}.",
				nameof(min)
			);
		}

		return AddSlot(new SlotInfo(_slotList.Count, name, SlotKind.Number, [], [], min, max, []));
	}

	/// <summary>Declares a slot that holds one of a fixed set of values.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="values">The allowed values. At least one, no duplicates.</param>
	public TemplateSchema OneOf(string name, params string[] values)
	{
		ArgumentNullException.ThrowIfNull(values);

		CheckSlotName(name);

		if (values.Length == 0)
		{
			throw new ArgumentException(
				$"{name}: a one-of slot needs at least one value.",
				nameof(values)
			);
		}

		if (
			values.Any(value => value is null)
			|| values.Distinct(StringComparer.Ordinal).Count() != values.Length
		)
		{
			throw new ArgumentException(
				$"{name}: the values must be set and different.",
				nameof(values)
			);
		}

		return AddSlot(
			new SlotInfo(_slotList.Count, name, SlotKind.OneOf, [], [], null, null, [.. values])
		);
	}

	/// <summary>Declares a transform that takes no arguments.</summary>
	/// <param name="name">The transform name, used as {slot.name}.</param>
	/// <param name="function">What the transform does. A null result is treated as empty text; an exception it throws is not caught and reaches the caller of Render.</param>
	public TemplateSchema Transform(string name, TemplateTransform function) =>
		Transform(name, 0, function);

	/// <summary>Declares a transform with a fixed number of arguments, used as {slot.name(arg)}.</summary>
	/// <param name="name">The transform name.</param>
	/// <param name="argCount">How many arguments every use must give.</param>
	/// <param name="function">What the transform does. A null result is treated as empty text; an exception it throws is not caught and reaches the caller of Render.</param>
	public TemplateSchema Transform(string name, int argCount, TemplateTransform function)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(function);
		ArgumentOutOfRangeException.ThrowIfNegative(argCount);

		if (!TemplateSyntax.IsIdentifier(name))
		{
			throw new ArgumentException($"\"{name}\" is not a valid transform name.", nameof(name));
		}

		if (_transforms.ContainsKey(name))
		{
			throw new ArgumentException($"The transform {name} is already declared.", nameof(name));
		}

		if (TemplateGrammar.IsMember(name))
		{
			throw new ArgumentException(
				$"{name} is a built-in grammar transform and cannot be declared again.",
				nameof(name)
			);
		}

		if (_propertyNames.Contains(name))
		{
			throw new ArgumentException(
				$"{name} is already a property of a slot; a property and a transform cannot share a name.",
				nameof(name)
			);
		}

		AddTransform(name, argCount, function);

		return this;
	}

	internal bool TryGetSlot(string name, [MaybeNullWhen(false)] out SlotInfo slot) =>
		_slots.TryGetValue(name, out slot);

	internal bool TryGetTransform(
		string name,
		[MaybeNullWhen(false)] out TransformInfo transform
	) => _transforms.TryGetValue(name, out transform);

	/// <summary>
	/// Declares a function that <c>{if}</c> conditions can call, such as <c>{if knows(rumour)}</c>. The same
	/// function type and checks as <see cref="ConditionSchema.Function" />.
	/// </summary>
	/// <param name="name">The function name. It cannot be a slot name or a reserved word.</param>
	/// <param name="function">What the function does. It receives the values and can read any slot by name.</param>
	/// <param name="arguments">The kind of each argument, in order.</param>
	public TemplateSchema Function(
		string name,
		ConditionFunction function,
		params ConditionArg[] arguments
	)
	{
		Conditions.Function(name, function, arguments);

		return this;
	}

	private static ConditionKind ConditionKindOf(SlotKind kind) =>
		kind switch
		{
			SlotKind.Flag => ConditionKind.Flag,
			SlotKind.Number => ConditionKind.Number,
			SlotKind.Text => ConditionKind.Text,
			SlotKind.OneOf => ConditionKind.OneOf,
			_ => ConditionKind.Other,
		};

	private static void CheckLimit(string name, double? limit)
	{
		if (limit is double value && !double.IsFinite(value))
		{
			throw new ArgumentException(
				$"{name}: the limits must be finite numbers.",
				nameof(limit)
			);
		}
	}

	private void CheckSlotName(string name)
	{
		if (!TemplateSyntax.IsIdentifier(name))
		{
			throw new ArgumentException(
				$"\"{name}\" is not a valid slot name; use letters, digits and underscores, not starting with a digit.",
				nameof(name)
			);
		}

		if (TemplateSyntax.IsKeyword(name))
		{
			throw new ArgumentException(
				$"{name} is a reserved word and cannot be a slot name.",
				nameof(name)
			);
		}

		if (_slots.ContainsKey(name))
		{
			throw new ArgumentException($"The slot {name} is already declared.", nameof(name));
		}
	}

	private void CheckProperties(string slot, string[] properties)
	{
		foreach (string property in properties)
		{
			if (property is null || !TemplateSyntax.IsIdentifier(property))
			{
				throw new ArgumentException(
					$"{slot}: \"{property}\" is not a valid property name.",
					nameof(properties)
				);
			}

			if (_transforms.ContainsKey(property) || TemplateGrammar.IsMember(property))
			{
				throw new ArgumentException(
					$"{slot}.{property} is also a transform; a property and a transform cannot share a name.",
					nameof(properties)
				);
			}
		}

		if (properties.Distinct(StringComparer.Ordinal).Count() != properties.Length)
		{
			throw new ArgumentException(
				$"{slot}: a property is declared twice.",
				nameof(properties)
			);
		}
	}

	private TemplateSchema AddSlot(SlotInfo slot)
	{
		Conditions.Add(
			slot.Name,
			ConditionKindOf(slot.Kind),
			slot.Min,
			slot.Max,
			slot.Values,
			slot.Describe()
		);
		_slots[slot.Name] = slot;
		_slotList.Add(slot);

		return this;
	}

	private void AddTransform(string name, int argCount, TemplateTransform function)
	{
		TransformInfo info = new(_transformList.Count, name, argCount, function);
		_transforms[name] = info;
		_transformList.Add(info);
	}
}
