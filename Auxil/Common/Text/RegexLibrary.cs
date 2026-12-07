namespace Auxil.Common.Text;

/// <summary>Pre-built regular expression fragments for common patterns.</summary>
[PublicAPI]
public static class RegexLibrary
{
	/// <summary>The absolute end-of-string anchor (<c>\z</c>).</summary>
	public const string ABSOLUTE_END_OF_STRING = @"\z";

	/// <summary>The any-character token (<c>.</c>).</summary>
	public const char ANY_CHARACTER = '.';

	/// <summary>The any-digit token (<c>\d</c>).</summary>
	public const string ANY_DIGIT = @"\d";

	/// <summary>The any-letter class (<c>\p{L}</c>).</summary>
	public const string ANY_LETTER = @"\p{L}";

	/// <summary>The any-lowercase-letter class (<c>\p{Ll}</c>).</summary>
	public const string ANY_LOWER_LETTER = @"\p{Ll}";

	/// <summary>The any-non-digit token (<c>\D</c>).</summary>
	public const string ANY_NON_DIGIT = @"\D";

	/// <summary>The any-non-letter class (<c>\P{L}</c>).</summary>
	public const string ANY_NON_LETTER = @"\P{L}";

	/// <summary>The any-non-lowercase-letter class (<c>\P{Ll}</c>).</summary>
	public const string ANY_NON_LOWER_LETTER = @"\P{Ll}";

	/// <summary>The any-non-uppercase-letter class (<c>\P{Lu}</c>).</summary>
	public const string ANY_NON_UPPER_LETTER = @"\P{Lu}";

	/// <summary>The any-non-white-space token (<c>\S</c>).</summary>
	public const string ANY_NON_WHITE_SPACE = @"\S";

	/// <summary>The any-non-word token (<c>\W</c>).</summary>
	public const string ANY_NON_WORD = @"\W";

	/// <summary>The any-uppercase-letter class (<c>\p{Lu}</c>).</summary>
	public const string ANY_UPPER_LETTER = @"\p{Lu}";

	/// <summary>The any-white-space token (<c>\s</c>).</summary>
	public const string ANY_WHITE_SPACE = @"\s";

	/// <summary>The any-word token (<c>\w</c>).</summary>
	public const string ANY_WORD = @"\w";

	/// <summary>The word boundary token (<c>\b</c>).</summary>
	public const string BOUNDARY = @"\b";

	/// <summary>Matches dotted abbreviations such as <c>U.S.A</c>.</summary>
	public const string DOTTED_ABBREVIATION = @"(?>[A-Za-z]\.){2,}[A-Za-z]?";

	/// <summary>The end-of-string anchor (<c>\Z</c>).</summary>
	public const string END_OF_STRING = @"\Z";

	/// <summary>Matches floating point numbers such as <c>-2.5</c>.</summary>
	public const string FLOAT = @"-?\d+(?:\.\d+)*";

	/// <summary>Matches hex colors such as <c>#fff</c> or <c>#aabbcc</c>.</summary>
	public const string HEX_COLOR = $"#(?:{HEX_DIGIT}{{6}}|{HEX_DIGIT}{{3}})";

	/// <summary>The hex digit class (<c>[A-Fa-f0-9]</c>).</summary>
	public const string HEX_DIGIT = "[A-Fa-f0-9]";

	/// <summary>Matches identifier-like tokens such as <c>foo_bar</c>.</summary>
	public const string IDENTIFIER = "[a-zA-Z_][a-zA-Z0-9_]*";

	/// <summary>Matches text within double quotes.</summary>
	public const string WITHIN_DOUBLE_QUOTES = "\"(?<content>.*?[^\\\\])?\"";

	/// <summary>Matches text within single quotes.</summary>
	public const string WITHIN_SINGLE_QUOTES = @"'(?<content>.*?[^\\])?'";

	/// <summary>Matches integer numbers such as <c>-7</c>.</summary>
	public const string INTEGER = @"-?\d+";

	/// <summary>The line break class (<c>[\r\n]</c>).</summary>
	public const string LINE_BREAK = @"[\r\n]";

	/// <summary>The non-word-boundary token (<c>\B</c>).</summary>
	public const string NON_BOUNDARY = @"\B";

	/// <summary>The one-or-more quantifier (<c>+</c>).</summary>
	public const char ONE_OR_MORE = '+';

	/// <summary>Matches punctuation and symbol characters.</summary>
	public const string PUNCTUATION = @"[\p{P}\p{S}]";

	/// <summary>The space-or-tab class (<c>[ \t]</c>).</summary>
	public const string SPACE_OR_TAB = @"[ \t]";

	/// <summary>The start-of-string anchor (<c>\A</c>).</summary>
	public const string START_OF_STRING = @"\A";

	/// <summary>The tab token (<c>\t</c>).</summary>
	public const string TAB = @"\t";

	/// <summary>Matches unsigned integers such as <c>42</c>.</summary>
	public const string UNSIGNED_INTEGER = @"\d+";

	/// <summary>The white-space class (<c>[ \t\r\n]</c>).</summary>
	public const string WHITE_SPACE = @"[ \t\r\n]";

	/// <summary>The zero-or-more quantifier (<c>*</c>).</summary>
	public const char ZERO_OR_MORE = '*';

	/// <summary>The zero-or-one quantifier (<c>?</c>).</summary>
	public const char ZERO_OR_ONE = '?';
}
