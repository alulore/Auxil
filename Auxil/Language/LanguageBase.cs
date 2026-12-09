using System.Globalization;
using Auxil.Language.Rbnf;

namespace Auxil.Language;

/// <summary>
/// The shared core of the supported languages. Only the languages in this library derive from it.
/// </summary>
[PublicAPI]
public abstract class LanguageBase : ILanguage
{
	private readonly PluralRule _cardinal;
	private readonly PluralRule _ordinal;
	private readonly ListPatternSet _lists;
	private readonly Lazy<RbnfSetup> _numbers;

	private protected LanguageBase(
		string code,
		string name,
		PluralRule cardinal,
		PluralRule ordinal,
		ListPatternSet lists,
		Func<RbnfLanguageData> data
	)
	{
		Code = code;
		Name = name;
		Culture = CultureInfo.GetCultureInfo(code);
		_cardinal = cardinal;
		_ordinal = ordinal;
		_lists = lists;
		_numbers = new Lazy<RbnfSetup>(() => RbnfSetup.Create(data(), cardinal, ordinal));
	}

	/// <inheritdoc />
	public string Code { get; }

	/// <inheritdoc />
	public string Name { get; }

	/// <inheritdoc />
	public CultureInfo Culture { get; }

	/// <inheritdoc />
	public IReadOnlyList<string> NumberRuleSets => _numbers.Value.Engine.PublicNames;

	/// <inheritdoc />
	public PluralCategory PluralOf(decimal count)
	{
		PluralOperands operands = PluralOperands.From(count);
		return _cardinal(in operands);
	}

	/// <inheritdoc />
	public PluralCategory PluralOf(long count)
	{
		PluralOperands operands = PluralOperands.From(count);
		return _cardinal(in operands);
	}

	/// <inheritdoc />
	public PluralCategory OrdinalPluralOf(long number)
	{
		PluralOperands operands = PluralOperands.From(number);
		return _ordinal(in operands);
	}

	/// <inheritdoc />
	public string JoinList(IReadOnlyList<string> items, ListStyle style = ListStyle.And) =>
		ListFormatter.Join(items, _lists.Of(style));

	/// <inheritdoc />
	public string NumberInWords(long number) =>
		_numbers.Value.Engine.Format(
			Require(_numbers.Value.Cardinal, "spellout-numbering"),
			number
		);

	/// <inheritdoc />
	public string NumberInWords(long number, string ruleSet)
	{
		ArgumentNullException.ThrowIfNull(ruleSet);
		RbnfEngine engine = _numbers.Value.Engine;
		return engine.Format(Require(engine.Find(ruleSet), ruleSet), number);
	}

	/// <inheritdoc />
	public string OrdinalInWords(long number) =>
		_numbers.Value.Engine.Format(
			Require(_numbers.Value.OrdinalWords, "spellout-ordinal"),
			number
		);

	/// <inheritdoc />
	public virtual string OrdinalNumber(long number) =>
		_numbers.Value.Engine.Format(
			Require(_numbers.Value.OrdinalNumber, "digits-ordinal"),
			number
		);

	/// <inheritdoc />
	public string Capitalize(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		if (text.Length == 0)
		{
			return text;
		}

		int length = StringInfo.GetNextTextElementLength(text);
		string head = text[..length];
		string title = Culture.TextInfo.ToTitleCase(head);
		return title == head ? text : string.Concat(title, text.AsSpan(length));
	}

	/// <summary>The number in digits with the group separator of the language.</summary>
	private protected string GroupedDigits(long number) => _numbers.Value.Engine.Digits(number);

	/// <summary>The language code.</summary>
	public override string ToString() => Code;

	private int Require(int index, string ruleSet) =>
		index >= 0
			? index
			: throw new NotSupportedException(
				$"{Name} has no '{ruleSet}' number rule set. Available: {string.Join(", ", NumberRuleSets)}."
			);
}
