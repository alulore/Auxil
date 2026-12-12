using System.Text;
using Auxil.Common.Text;

namespace Auxil.Extensions;

internal sealed class ContextualSplitter(char[] separators, ContextualStringSplitOptions options)
{
	private readonly StringBuilder _word = new();
	private readonly List<string> _result = [];
	private bool _currentIsDigit;
	private bool _currentIsAcronym;

	public string[] Split(string text)
	{
		foreach (char c in text)
		{
			Consume(c);
		}

		AddWord(_word.ToString());

		return _result.ToArray();
	}

	private void Consume(char c)
	{
		if (separators.Contains(c))
		{
			FlushWord();
			return;
		}

		if (options.IncludeNumbers && ConsumeDigitRun(c))
		{
			return;
		}

		if (options.IncludeAcronyms && ConsumeAcronymBoundary(c))
		{
			return;
		}

		_word.Append(c);
	}

	private bool ConsumeDigitRun(char c)
	{
		if (char.IsDigit(c))
		{
			if (!_word.IsEmpty && !_currentIsDigit)
			{
				FlushWord();
			}

			_currentIsDigit = true;
			_word.Append(c);
			return true;
		}

		if (_currentIsDigit)
		{
			FlushWord();
			_currentIsDigit = false;
		}

		return false;
	}

	private bool ConsumeAcronymBoundary(char c)
	{
		if (char.IsLetter(c) && char.IsUpper(c))
		{
			string lastStringChar = _word.PeekBack();
			string secondLastStringChar = _word.PeekBack(2);

			bool addWordBeforeAcronyms =
				!lastStringChar.IsNullOrEmpty()
				&& !secondLastStringChar.IsNullOrEmpty()
				&& char.IsLower(secondLastStringChar[0])
				&& char.IsUpper(lastStringChar[0]);

			if (!_word.IsEmpty && addWordBeforeAcronyms)
			{
				AddWord(_word.ToString()[..^1]);
				_word.Clear().Append(lastStringChar[0]).Append(c);
				_currentIsAcronym = true;
				return true;
			}
		}

		if (char.IsLetter(c) && char.IsLower(c) && _currentIsAcronym)
		{
			_currentIsAcronym = false;
			string acronym = _word.ToString();

			if (acronym.Length > 1 && char.IsUpper(acronym[^1]))
			{
				AddWord(acronym[..^1]);
				_word.Clear().Append(acronym[^1]).Append(c);
				return true;
			}

			FlushWord();
		}

		return false;
	}

	private void FlushWord()
	{
		AddWord(_word.ToString());
		_word.Clear();
	}

	private void AddWord(string word)
	{
		word = options.TrimEntries ? word.Trim() : word;

		if (options.RemoveEmptyEntries && word.IsNullOrEmpty())
		{
			return;
		}

		_result.Add(word);
	}
}
