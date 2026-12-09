using System.Buffers;
using System.Collections.Frozen;

namespace Auxil.Language.Segments;

/// <summary>
/// The English ("Porter2") stemmer, implemented from the algorithm description at
/// <see href="https://snowballstem.org/algorithms/english/stemmer.html" /> as published for Snowball 3.1.0. That
/// revision has the exceptional R1 prefixes (gener, commun, arsen, past, univers, later, emerg, organ, inter), the
/// -ing exceptions in step 1b (dying, inning, herring, even), the proceed/exceed/succeed exception, the -ogist rule
/// and the "do not undouble after exactly a, e or o" rule. A right single quotation mark counts as an apostrophe.
/// The text must already be lower case. A stemmer instance stems one word.
/// </summary>
internal sealed class EnglishStemmer
{
	private const string VOWELS = "aeiouy";
	private const string VALID_LI = "cdeghkmnrt";
	private const string EXCEPTIONAL_ING = "inn out cann herr earr even";

	private static readonly SearchValues<char> VowelValues = SearchValues.Create(VOWELS);

	private static readonly string[] R1Prefixes =
	[
		"gener",
		"commun",
		"arsen",
		"past",
		"univers",
		"later",
		"emerg",
		"organ",
		"inter",
	];

	private static readonly FrozenDictionary<string, string> Exceptions = new Dictionary<
		string,
		string
	>
	{
		["skis"] = "ski",
		["skies"] = "sky",
		["idly"] = "idl",
		["gently"] = "gentl",
		["ugly"] = "ugli",
		["early"] = "earli",
		["only"] = "onli",
		["singly"] = "singl",
		["sky"] = "sky",
		["news"] = "news",
		["howe"] = "howe",
		["atlas"] = "atlas",
		["cosmos"] = "cosmos",
		["bias"] = "bias",
		["andes"] = "andes",
	}.ToFrozenDictionary(StringComparer.Ordinal);

	private static readonly StemSuffix[] Possessives = Sorted("'s'", "'s", "'");

	private static readonly StemSuffix[] Verbal = Sorted(
		"eedly",
		"eed",
		"ingly",
		"edly",
		"ing",
		"ed"
	);

	private static readonly StemSuffix[] Step2 = Sorted(
		"tional=tion",
		"enci=ence",
		"anci=ance",
		"abli=able",
		"entli=ent",
		"izer=ize",
		"ization=ize",
		"ational=ate",
		"ation=ate",
		"ator=ate",
		"alism=al",
		"aliti=al",
		"alli=al",
		"fulness=ful",
		"ousli=ous",
		"ousness=ous",
		"iveness=ive",
		"iviti=ive",
		"biliti=ble",
		"bli=ble",
		"ogist=og",
		"ogi=og",
		"fulli=ful",
		"lessli=less",
		"li="
	);

	private static readonly StemSuffix[] Step3 = Sorted(
		"tional=tion",
		"ational=ate",
		"alize=al",
		"icate=ic",
		"iciti=ic",
		"ical=ic",
		"ful=",
		"ness=",
		"ative="
	);

	private static readonly StemSuffix[] Step4 = Sorted(
		"al=",
		"ance=",
		"ence=",
		"er=",
		"ic=",
		"able=",
		"ible=",
		"ant=",
		"ement=",
		"ment=",
		"ent=",
		"ism=",
		"ate=",
		"iti=",
		"ous=",
		"ive=",
		"ize=",
		"ion="
	);

	private string _word;
	private int _r1;
	private int _r2;

	private EnglishStemmer(string word)
	{
		_word = word;
	}

	/// <summary>Stems a lower-case word.</summary>
	/// <param name="word">The word.</param>
	internal static string Stem(string word)
	{
		string text = word.Replace('’', '\'');

		if (Exceptions.TryGetValue(text, out string? known))
		{
			return known;
		}

		return text.Length < 3 ? text : new EnglishStemmer(text).Run();
	}

	private static StemSuffix[] Sorted(params string[] entries) =>
		[
			.. entries
				.Select(e => e.Split('='))
				.Select(p => new StemSuffix(p[0], p.Length > 1 ? p[1] : ""))
				.OrderByDescending(s => s.Text.Length),
		];

	private static bool IsVowel(char value) => VOWELS.Contains(value, StringComparison.Ordinal);

	private static bool IsDouble(string word) =>
		word.Length >= 2
		&& word[^1] == word[^2]
		&& "bdfgmnprt".Contains(word[^1], StringComparison.Ordinal);

	private string Run()
	{
		Prelude();
		MarkRegions();
		Step1a();

		if (_word.Length == 0)
		{
			return string.Empty;
		}

		Step1b();
		Step1c();
		Step2Replace();
		Step3Replace();
		Step4Delete();
		Step5();
		return _word.Replace('Y', 'y');
	}

	private void Prelude()
	{
		char[] letters = (_word[0] == '\'' ? _word[1..] : _word).ToCharArray();

		for (int i = 0; i < letters.Length; i++)
		{
			if (letters[i] == 'y' && (i == 0 || IsVowel(letters[i - 1])))
			{
				letters[i] = 'Y';
			}
		}

		_word = new string(letters);
	}

	private void MarkRegions()
	{
		string? prefix = R1Prefixes.FirstOrDefault(p =>
			_word.StartsWith(p, StringComparison.Ordinal)
		);
		_r1 = prefix?.Length ?? RegionAfter(0);
		_r2 = RegionAfter(_r1);
	}

	private int RegionAfter(int from)
	{
		int index = from;

		while (index < _word.Length && !IsVowel(_word[index]))
		{
			index++;
		}

		while (index < _word.Length && IsVowel(_word[index]))
		{
			index++;
		}

		return Math.Min(index + 1, _word.Length);
	}

	private bool EndsWithShortSyllable(int end)
	{
		bool pattern =
			end >= 3
			&& !IsVowel(_word[end - 3])
			&& IsVowel(_word[end - 2])
			&& !IsVowel(_word[end - 1])
			&& _word[end - 1] is not ('w' or 'x' or 'Y');

		bool atStart = end == 2 && IsVowel(_word[0]) && !IsVowel(_word[1]);
		return pattern
			|| atStart
			|| _word.AsSpan(0, end).EndsWith("past", StringComparison.Ordinal);
	}

	private StemSuffix? Longest(StemSuffix[] table) =>
		Array.Find(table, s => _word.EndsWith(s.Text, StringComparison.Ordinal));

	private void Replace(StemSuffix suffix) =>
		_word = string.Concat(
			_word.AsSpan(0, _word.Length - suffix.Text.Length),
			suffix.Replacement
		);

	private void Step1a()
	{
		StemSuffix? possessive = Longest(Possessives);

		if (possessive is not null)
		{
			Replace(possessive);
		}

		if (_word.EndsWith("sses", StringComparison.Ordinal))
		{
			_word = _word[..^2];
		}
		else if (
			_word.EndsWith("ied", StringComparison.Ordinal)
			|| _word.EndsWith("ies", StringComparison.Ordinal)
		)
		{
			_word = string.Concat(_word.AsSpan(0, _word.Length - 3), _word.Length > 4 ? "i" : "ie");
		}
		else if (
			_word.Length > 1
			&& _word[^1] == 's'
			&& !_word.EndsWith("us", StringComparison.Ordinal)
			&& !_word.EndsWith("ss", StringComparison.Ordinal)
		)
		{
			DeleteSIfVowelBefore();
		}
	}

	private void DeleteSIfVowelBefore()
	{
		if (_word.AsSpan(0, _word.Length - 2).IndexOfAny(VowelValues) >= 0)
		{
			_word = _word[..^1];
		}
	}

	private void Step1b()
	{
		StemSuffix? suffix = Longest(Verbal);

		if (suffix is null)
		{
			return;
		}

		int start = _word.Length - suffix.Text.Length;
		string before = _word[..start];

		if (suffix.Text.StartsWith("eed", StringComparison.Ordinal))
		{
			ReplaceEed(start, before);
		}
		else if (
			(suffix.Text != "ing" || !TryExceptionalIng(before))
			&& before.AsSpan().IndexOfAny(VowelValues) >= 0
		)
		{
			_word = before;
			FixEnding();
		}
	}

	private void ReplaceEed(int start, string before)
	{
		if (start >= _r1 && before is not ("proc" or "exc" or "succ"))
		{
			_word = before + "ee";
		}
	}

	private bool TryExceptionalIng(string before)
	{
		if (before.Length == 2 && before[1] == 'y' && !IsVowel(before[0]))
		{
			_word = before[0] + "ie";
			return true;
		}

		return EXCEPTIONAL_ING.Split(' ').Contains(before);
	}

	private void FixEnding()
	{
		if (
			_word.EndsWith("at", StringComparison.Ordinal)
			|| _word.EndsWith("bl", StringComparison.Ordinal)
			|| _word.EndsWith("iz", StringComparison.Ordinal)
		)
		{
			_word += "e";
		}
		else if (IsDouble(_word))
		{
			bool keep = _word.Length == 3 && _word[0] is 'a' or 'e' or 'o';
			_word = keep ? _word : _word[..^1];
		}
		else if (_r1 == _word.Length && EndsWithShortSyllable(_word.Length))
		{
			_word += "e";
		}
	}

	private void Step1c()
	{
		int last = _word.Length - 1;

		if (_word[last] is 'y' or 'Y' && last >= 2 && !IsVowel(_word[last - 1]))
		{
			_word = string.Concat(_word.AsSpan(0, last), "i");
		}
	}

	private void Step2Replace()
	{
		StemSuffix? suffix = Longest(Step2);
		int start = suffix is null ? 0 : _word.Length - suffix.Text.Length;

		if (suffix is null || start < _r1 || !Step2Allows(suffix, start))
		{
			return;
		}

		Replace(suffix);
	}

	private bool Step2Allows(StemSuffix suffix, int start) =>
		suffix.Text switch
		{
			"ogi" => start > 0 && _word[start - 1] == 'l',
			"li" => start > 0 && VALID_LI.Contains(_word[start - 1], StringComparison.Ordinal),
			_ => true,
		};

	private void Step3Replace()
	{
		StemSuffix? suffix = Longest(Step3);

		if (suffix is null)
		{
			return;
		}

		int start = _word.Length - suffix.Text.Length;
		bool allowed = suffix.Text == "ative" ? start >= _r2 : start >= _r1;

		if (allowed)
		{
			Replace(suffix);
		}
	}

	private void Step4Delete()
	{
		StemSuffix? suffix = Longest(Step4);

		if (suffix is null)
		{
			return;
		}

		int start = _word.Length - suffix.Text.Length;
		bool allowed =
			start >= _r2 && (suffix.Text != "ion" || (start > 0 && _word[start - 1] is 's' or 't'));

		if (allowed)
		{
			Replace(suffix);
		}
	}

	private void Step5()
	{
		int last = _word.Length - 1;

		bool deleteE =
			_word[last] == 'e' && (last >= _r2 || (last >= _r1 && !EndsWithShortSyllable(last)));

		bool deleteL = _word[last] == 'l' && last >= _r2 && last > 0 && _word[last - 1] == 'l';

		if (deleteE || deleteL)
		{
			_word = _word[..last];
		}
	}
}
