using System.Globalization;

namespace Auxil.Conditions;

internal static class ExpressionTokenizer
{
	internal static List<Token> Tokenize(string text, int start, int end)
	{
		List<Token> tokens = [];
		int pos = start;

		while (true)
		{
			while (pos < end && char.IsWhiteSpace(text[pos]))
			{
				pos++;
			}

			if (pos >= end)
			{
				tokens.Add(new Token(TokenKind.End, end, end, string.Empty, 0));

				return tokens;
			}

			Token token = ReadToken(text, pos, end);
			tokens.Add(token);
			pos = token.End;

			if (token.Kind == TokenKind.Bad)
			{
				tokens.Add(new Token(TokenKind.End, end, end, string.Empty, 0));

				return tokens;
			}
		}
	}

	private static Token ReadToken(string text, int pos, int end)
	{
		char c = text[pos];

		return c switch
		{
			'(' => new Token(TokenKind.Open, pos, pos + 1, "(", 0),
			')' => new Token(TokenKind.Close, pos, pos + 1, ")", 0),
			'[' => new Token(TokenKind.OpenList, pos, pos + 1, "[", 0),
			']' => new Token(TokenKind.CloseList, pos, pos + 1, "]", 0),
			',' => new Token(TokenKind.Comma, pos, pos + 1, ",", 0),
			'"' => ReadString(text, pos, end),
			'=' or '!' or '<' or '>' => ReadCompare(text, pos, end),
			_ when char.IsAsciiDigit(c)
					|| (c == '-' && pos + 1 < end && char.IsAsciiDigit(text[pos + 1])) =>
				ReadNumber(text, pos, end),
			_ when ConditionSyntax.IsIdentifierStart(c) => ReadWord(text, pos, end),
			_ => new Token(TokenKind.Bad, pos, pos + 1, c.ToString(), 0),
		};
	}

	private static Token ReadString(string text, int pos, int end)
	{
		int close = text.IndexOf('"', pos + 1, end - pos - 1, StringComparison.Ordinal);

		return close < 0
			? new Token(TokenKind.Bad, pos, end, text[pos..end], 0)
			: new Token(TokenKind.Text, pos, close + 1, text[(pos + 1)..close], 0);
	}

	private static Token ReadCompare(string text, int pos, int end)
	{
		bool pair = pos + 1 < end && text[pos + 1] == '=';
		string symbol = pair ? text.Substring(pos, 2) : text[pos].ToString();
		bool valid = symbol is "==" or "!=" or "<=" or ">=" or "<" or ">";

		return new Token(
			valid ? TokenKind.Compare : TokenKind.Bad,
			pos,
			pos + symbol.Length,
			symbol,
			0
		);
	}

	internal static Token ReadNumber(string text, int pos, int end)
	{
		int i = pos + 1;

		while (i < end && char.IsAsciiDigit(text[i]))
		{
			i++;
		}

		if (i + 1 < end && text[i] == '.' && char.IsAsciiDigit(text[i + 1]))
		{
			i++;

			while (i < end && char.IsAsciiDigit(text[i]))
			{
				i++;
			}
		}

		string literal = text[pos..i];
		bool parsed = double.TryParse(
			literal,
			NumberStyles.Float,
			CultureInfo.InvariantCulture,
			out double number
		);

		return new Token(
			parsed && double.IsFinite(number) ? TokenKind.Number : TokenKind.Bad,
			pos,
			i,
			literal,
			number
		);
	}

	internal static Token ReadWord(string text, int pos, int end)
	{
		int i = pos;

		while (i < end && ConditionSyntax.IsIdentifierPart(text[i]))
		{
			i++;
		}

		return new Token(TokenKind.Word, pos, i, text[pos..i], 0);
	}
}
