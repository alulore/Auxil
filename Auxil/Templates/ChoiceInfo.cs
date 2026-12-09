namespace Auxil.Templates;

internal sealed class ChoiceInfo
{
	internal ChoiceInfo(string key, int[] starts)
	{
		Key = key;
		Starts = starts;
		Candidates = [.. Enumerable.Range(0, starts.Length)];
	}

	internal string Key { get; }

	internal int[] Starts { get; }

	internal int[] Candidates { get; }
}
