using System.Collections.Frozen;
using System.Globalization;
using Auxil.Language.Rbnf;
using Auxil.Language.Segments;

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
		Abbreviations = new Abbreviations(Generated.SentenceSuppressions.For(code));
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

	/// <summary>The CLDR abbreviations after which a sentence does not end.</summary>
	internal Abbreviations Abbreviations { get; }

	/// <summary>
	/// The abbreviations matched without regard to case, for capitalization only: a lower-case "mr." in
	/// "then mr. smith left" does not end a sentence. Sentence splitting keeps the case-sensitive
	/// <see cref="Abbreviations" />.
	/// </summary>
	internal Abbreviations CaseInsensitiveAbbreviations =>
		field ??= Abbreviations.IgnoringCase(OrdinaryWordAbbreviations);

	/// <summary>Lower-case words that CLDR lists as capitalized abbreviations but that end sentences when written lower case.</summary>
	internal virtual IReadOnlySet<string> OrdinaryWordAbbreviations => FrozenSet<string>.Empty;

	/// <summary>Whether the language has upper and lower case.</summary>
	internal virtual bool HasCase => true;

	/// <summary>Whether a word is one character, so text may be cut after any grapheme.</summary>
	internal virtual bool WordsAreCharacters => false;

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
	public string ByCount(long count, PluralForms forms)
	{
		ArgumentNullException.ThrowIfNull(forms);
		return forms.Of(PluralOf(count));
	}

	/// <inheritdoc />
	public string ByCount(decimal count, PluralForms forms)
	{
		ArgumentNullException.ThrowIfNull(forms);
		return forms.Of(PluralOf(count));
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

	/// <inheritdoc />
	public IReadOnlyList<string> Words(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return WordLists.Of(text);
	}

	/// <inheritdoc />
	public WordRangeEnumerator WordRanges(ReadOnlySpan<char> text) => new(text);

	/// <inheritdoc />
	public IReadOnlyList<string> Sentences(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return SentenceLists.Of(text, Abbreviations);
	}

	/// <inheritdoc />
	public SentenceRangeEnumerator SentenceRanges(ReadOnlySpan<char> text) =>
		new(text, Abbreviations, true);

	/// <inheritdoc />
	public int CountWords(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return WordLists.Count(text);
	}

	/// <inheritdoc />
	public int CountSentences(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return SentenceLists.Count(text, Abbreviations);
	}

	/// <inheritdoc />
	public int CountUniqueWords(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return WordStatistics.Unique(this, text);
	}

	/// <inheritdoc />
	public IReadOnlyDictionary<string, int> WordFrequency(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return WordStatistics.Frequency(this, text);
	}

	/// <inheritdoc />
	public string CapitalizeSentences(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return SentenceCase.Apply(this, text);
	}

	/// <inheritdoc />
	public string Shorten(string text, int maxLength, string ellipsis = "…")
	{
		ArgumentNullException.ThrowIfNull(text);
		ArgumentNullException.ThrowIfNull(ellipsis);
		return Shortener.Shorten(this, text, maxLength, ellipsis);
	}

	/// <inheritdoc />
	public IReadOnlyList<string> ContentWords(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		return ContentWordList.Of(this, text);
	}

	/// <inheritdoc />
	public double Similarity(string first, string second)
	{
		ArgumentNullException.ThrowIfNull(first);
		ArgumentNullException.ThrowIfNull(second);
		return LineSimilarity.Of(this, first, second);
	}

	/// <summary>Whether a lower-case word is a stop word that carries no meaning on its own.</summary>
	/// <param name="word">The lower-case word.</param>
	internal virtual bool IsStopWord(string word) => false;

	/// <summary>The stem of a lower-case word. Languages without a stemmer return the word.</summary>
	/// <param name="word">The lower-case word.</param>
	internal virtual string Stem(string word) => word;

	/// <summary>The number in digits with the group separator of the language.</summary>
	private protected string GroupedDigits(long number) => _numbers.Value.Engine.Digits(number);

	/// <summary>The number in digits with the language's group separator, for the template engine.</summary>
	internal string Digits(long number) => GroupedDigits(number);

	/// <summary>The language code.</summary>
	public override string ToString() => Code;

	private int Require(int index, string ruleSet) =>
		index >= 0
			? index
			: throw new NotSupportedException(
				$"{Name} has no '{ruleSet}' number rule set. Available: {string.Join(", ", NumberRuleSets)}."
			);
}
