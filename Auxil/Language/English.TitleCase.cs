using System.Text;
using Auxil.Language.Generated;

namespace Auxil.Language;

public sealed partial class English
{
	/// <summary>
	/// Writes text in English title case: "The Lord of the Rings", "A Tale of Two Cities", "Of Mice and Men".
	/// <list type="bullet">
	/// <item>The first and last word, and a word after a colon, question mark, exclamation mark or dash, always start with a capital.</item>
	/// <item>A full stop does not start a new clause, because it may end an abbreviation ("U.S.").</item>
	/// <item>The minor words a, an, the, and, but, or, nor, for, so, yet, as, at, by, in, of, off, on, per, to, via, with,
	/// from, into, onto, upon and than are lower case anywhere else. Every other word starts with a capital and the rest is lower case.</item>
	/// <item>A hyphenated word has each part capitalized, except that a minor word between the first and last part
	/// stays lower case: "Up-to-Date", "Well-Known", "Mother-in-Law".</item>
	/// <item>Words in all caps ("NASA", "FBI") and words with an inner capital ("iPhone", "McDonald", "O'Brien") are
	/// kept as written. That also means a text written entirely in capitals is returned unchanged.</item>
	/// <item>White space and punctuation around words are kept as they are.</item>
	/// </list>
	/// </summary>
	/// <param name="text">The text. An empty text is returned as it is.</param>
	public string TitleCase(string text)
	{
		ArgumentNullException.ThrowIfNull(text);
		List<(int Start, int End)> words = [];
		int index = 0;

		while (index < text.Length)
		{
			if (char.IsWhiteSpace(text[index]))
			{
				index++;
				continue;
			}

			int start = index;

			while (index < text.Length && !char.IsWhiteSpace(text[index]))
			{
				index++;
			}

			words.Add((start, index));
		}

		StringBuilder result = new();
		int copied = 0;
		bool afterBreak = false;

		for (int i = 0; i < words.Count; i++)
		{
			(int start, int end) = words[i];
			result.Append(text, copied, start - copied);
			string word = text[start..end];
			bool first = i == 0 || afterBreak;
			result.Append(TitleCaseWord(word, first, i == words.Count - 1));
			afterBreak = EndsClause(word);
			copied = end;
		}

		return result.Append(text, copied, text.Length - copied).ToString();
	}

	private static bool EndsClause(string word)
	{
		string trimmed = word.TrimEnd('"', '\'', ')', ']', '”', '’');
		return trimmed.Length > 0 && trimmed[^1] is ':' or '?' or '!' or '—' or '–';
	}

	private string TitleCaseWord(string word, bool first, bool last)
	{
		string[] parts = word.Split('-');
		StringBuilder result = new();

		for (int i = 0; i < parts.Length; i++)
		{
			bool firstPart = i == 0;
			bool lastPart = i == parts.Length - 1;
			bool edge = (first && firstPart) || (last && lastPart);
			bool hyphenEdge = parts.Length > 1 && (firstPart || lastPart);
			result.Append(i == 0 ? string.Empty : "-");
			result.Append(TitleCasePart(parts[i], edge || hyphenEdge));
		}

		return result.ToString();
	}

	private string TitleCasePart(string part, bool capitalize)
	{
		int start = 0;
		int end = part.Length;

		while (start < end && !char.IsLetterOrDigit(part[start]))
		{
			start++;
		}

		while (end > start && !char.IsLetterOrDigit(part[end - 1]))
		{
			end--;
		}

		string core = part[start..end];

		if (core.Length == 0 || IsKeptAsWritten(core))
		{
			return part;
		}

		string lower = Culture.TextInfo.ToLower(core);
		string cased =
			!capitalize && EnglishWords.TitleMinorWords.Contains(lower) ? lower : Capitalize(lower);
		return string.Concat(part.AsSpan(0, start), cased, part.AsSpan(end));
	}

	private static bool IsKeptAsWritten(string core)
	{
		if (
			EnglishText.IsShouting(core)
			|| (core.Length >= 2 && core.All(c => !char.IsLower(c)) && core.Any(char.IsUpper))
		)
		{
			return true;
		}

		return core.Skip(1).Any(char.IsUpper);
	}
}
