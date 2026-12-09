namespace Auxil.Common;

/// <summary>The rules for what a key may look like. See <see cref="Id{T}" />.</summary>
internal static class IdKeys
{
	internal static string? Problem(string? key)
	{
		if (key is null)
		{
			return "an id cannot be null";
		}

		if (key.Length == 0)
		{
			return "an id cannot be empty";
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

		return atPartStart ? $"id '{key}' cannot end with '/'" : null;
	}

	private static string? StartProblem(string key, int index)
	{
		char c = key[index];

		return c switch
		{
			'/' => $"id '{key}' has an empty part at position {index}",
			_ when IsStart(c) => null,
			_ => CharacterProblem(key, index) ?? StartCharacterProblem(key, index),
		};
	}

	private static string StartCharacterProblem(string key, int index) =>
		$"id '{key}' must start each part with a lower-case letter or a digit, but has '{key[index]}' at position {index}";

	private static string? CharacterProblem(string key, int index)
	{
		char c = key[index];

		if (IsStart(c) || c is '-' or '_' or '.' or '/')
		{
			return null;
		}

		if (char.IsUpper(c))
		{
			return $"id '{key}' must be lower case, such as '{key.ToLowerInvariant()}'";
		}

		return char.IsWhiteSpace(c)
			? $"id '{key}' cannot contain white space; use '-' or '_'"
			: $"id '{key}' cannot contain '{c}'; use lower-case letters, digits, '-', '_', '.' and '/'";
	}

	private static bool IsStart(char c) => c is >= 'a' and <= 'z' or >= '0' and <= '9';
}
