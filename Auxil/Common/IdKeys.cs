namespace Auxil.Common;

/// <summary>The rules for what a key may look like. See <see cref="Id{T}" />.</summary>
internal static class IdKeys
{
	internal static string? Problem(string? key)
	{
		if (key is null)
		{
			return "An id cannot be null.";
		}

		if (key.Length == 0)
		{
			return "An id cannot be empty.";
		}

		bool atPartStart = true;

		for (int i = 0; i < key.Length; i++)
		{
			char c = key[i];
			string? problem = atPartStart ? StartProblem(key, i) : CharacterProblem(key, i);

			if (problem is not null)
			{
				return problem;
			}

			atPartStart = c == '/';
		}

		return atPartStart ? $"The id '{key}' cannot end with '/'." : null;
	}

	private static string? StartProblem(string key, int index)
	{
		char c = key[index];

		return c switch
		{
			'/' => $"The id '{key}' has an empty part before the '/' at position {index}.",
			_ when IsStart(c) => null,
			_ => CharacterProblem(key, index) ?? StartCharacterProblem(key, index),
		};
	}

	private static string StartCharacterProblem(string key, int index) =>
		$"The id '{key}' has '{key[index]}' at position {index}, but each part must start with a lower-case letter or a digit.";

	private static string? CharacterProblem(string key, int index)
	{
		char c = key[index];

		if (IsStart(c) || c is '-' or '_' or '.' or '/')
		{
			return null;
		}

		if (char.IsUpper(c))
		{
			return $"The id '{key}' has the upper-case letter '{c}' at position {index}; ids are lower case, such as '{key.ToLowerInvariant()}'.";
		}

		return char.IsWhiteSpace(c)
			? $"The id '{key}' has white space at position {index}; use '-' or '_' instead."
			: $"The id '{key}' has the character '{c}' at position {index}; ids use lower-case letters, digits, '-', '_', '.' and '/'.";
	}

	private static bool IsStart(char c) => c is >= 'a' and <= 'z' or >= '0' and <= '9';
}
