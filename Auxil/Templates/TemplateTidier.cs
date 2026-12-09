using System.Buffers;
using System.Text;

namespace Auxil.Templates;

internal ref struct TemplateTidier
{
	private const int STACK_LIMIT = 512;

	private readonly TemplateTidy _options;
	private readonly Span<char> _output;
	private int _length;
	private bool _quoteOpen;

	private TemplateTidier(Span<char> output, TemplateTidy options)
	{
		_output = output;
		_options = options;
	}

	internal static string Finish(StringBuilder raw, TemplateTidy options)
	{
		if (options.IsOff)
		{
			return raw.ToString();
		}

		int length = raw.Length;

		if (length <= STACK_LIMIT)
		{
			Span<char> buffer = stackalloc char[STACK_LIMIT];

			return Tidy(raw, buffer[..length], options);
		}

		char[] rented = ArrayPool<char>.Shared.Rent(length);

		try
		{
			return Tidy(raw, rented.AsSpan(0, length), options);
		}
		finally
		{
			ArrayPool<char>.Shared.Return(rented);
		}
	}

	internal static string Apply(string text, TemplateTidy options)
	{
		Span<char> output =
			text.Length <= STACK_LIMIT ? stackalloc char[STACK_LIMIT] : new char[text.Length];

		return new TemplateTidier(output, options).Run(text);
	}

	private static string Tidy(StringBuilder raw, Span<char> input, TemplateTidy options)
	{
		raw.CopyTo(0, input, input.Length);
		Span<char> output =
			input.Length <= STACK_LIMIT ? stackalloc char[STACK_LIMIT] : new char[input.Length];

		return new TemplateTidier(output, options).Run(input);
	}

	private string Run(ReadOnlySpan<char> input)
	{
		foreach (char c in input)
		{
			Append(c);
		}

		if (_options.Trim)
		{
			TrimEnd();
		}

		if (_options.CapitalizeFirst)
		{
			CapitalizeFirst();
		}

		return new string(_output[.._length]);
	}

	private void Append(char c)
	{
		if (c == ' ')
		{
			AppendSpace();

			return;
		}

		if (_options.Trim && _length == 0 && char.IsWhiteSpace(c))
		{
			return;
		}

		if (c is ',' or '.' or '!' or '?' or ';' or ':')
		{
			AppendPunctuation(c);
		}
		else if (c is ')' or ']' or '}' or '”' or '’')
		{
			AppendCloser(c);
		}
		else if (c == '"')
		{
			AppendQuote();
		}
		else
		{
			Put(c);
		}
	}

	private void AppendSpace()
	{
		bool skip =
			(_options.Trim && _length == 0)
			|| (_options.CollapseSpaces && _length > 0 && _output[_length - 1] == ' ')
			|| (_options.TightBrackets && AfterOpener());

		if (!skip)
		{
			Put(' ');
		}
	}

	private readonly bool AfterOpener() =>
		_length > 0
		&& (
			_output[_length - 1] is '(' or '[' or '{' or '“' or '‘'
			|| (_output[_length - 1] == '"' && _quoteOpen)
		);

	private void AppendPunctuation(char c)
	{
		if (_options.TightPunctuation)
		{
			TrimSpaces();
		}

		if (_options.CollapseCommas)
		{
			int comma = LastNonSpace();

			if (comma >= 0 && _output[comma] == ',')
			{
				if (c == ',')
				{
					return;
				}

				_length = comma;

				if (_options.TightPunctuation)
				{
					TrimSpaces();
				}
			}
		}

		Put(c);
	}

	private void AppendCloser(char c)
	{
		if (_options.TightBrackets)
		{
			TrimSpaces();
		}

		Put(c);
	}

	private void AppendQuote()
	{
		if (_quoteOpen && _options.TightBrackets)
		{
			TrimSpaces();
		}

		_quoteOpen = !_quoteOpen;
		Put('"');
	}

	private readonly int LastNonSpace()
	{
		int i = _length - 1;

		while (i >= 0 && _output[i] == ' ')
		{
			i--;
		}

		return i;
	}

	private void TrimSpaces()
	{
		while (_length > 0 && _output[_length - 1] == ' ')
		{
			_length--;
		}
	}

	private void TrimEnd()
	{
		while (_length > 0 && char.IsWhiteSpace(_output[_length - 1]))
		{
			_length--;
		}
	}

	private void Put(char c) => _output[_length++] = c;

	private readonly void CapitalizeFirst()
	{
		ReadOnlySpan<char> text = _output[.._length];
		int i = 0;

		while (i < text.Length)
		{
			Rune.DecodeFromUtf16(text[i..], out Rune rune, out int consumed);

			if (Rune.IsLetter(rune))
			{
				UppercaseAt(i, rune, consumed);

				return;
			}

			if (!Rune.IsWhiteSpace(rune) && !Rune.IsPunctuation(rune))
			{
				return;
			}

			i += consumed;
		}
	}

	private readonly void UppercaseAt(int index, Rune rune, int consumed)
	{
		Rune upper = Rune.ToUpperInvariant(rune);

		if (upper.Utf16SequenceLength == consumed)
		{
			upper.EncodeToUtf16(_output[index..]);
		}
	}
}
