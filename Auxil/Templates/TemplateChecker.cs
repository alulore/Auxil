using Auxil.Randomness;

namespace Auxil.Templates;

internal sealed class TemplateChecker
{
	private readonly string _name;
	private readonly Template _template;
	private readonly TemplateCheckOptions _options;
	private readonly List<CheckDimension> _dimensions;
	private readonly int[] _radices;
	private readonly Dictionary<string, TemplateCheckIssue> _issues = [];
	private readonly HashSet<char> _literalChars;
	private readonly TemplateValues _values;
	private readonly int[] _forced;
	private readonly bool[] _hits;

	internal TemplateChecker(string name, Template template, TemplateCheckOptions options)
	{
		_name = name;
		_template = template;
		_options = options;
		TemplateProgram program = template.Program;
		_dimensions =
		[
			.. program.Dims.Select(key =>
				CheckDimension.Create(
					key,
					template.Schema.SlotList,
					program,
					options.SampleText,
					template.Schema.Language
				)
			),
		];
		_radices =
		[
			.. _dimensions
				.Select(d => d.Count)
				.Concat(program.Choices.Select(c => c.Starts.Length)),
		];
		_literalChars = [.. program.Texts.SelectMany(text => text)];
		_values = new TemplateValues(template.Schema) { TrackGaps = true };
		_forced = new int[program.Choices.Length];
		_hits = new bool[program.Branches.Length];
	}

	internal List<TemplateCheckIssue> Run()
	{
		long total = Total();
		bool sampled = total > _options.MaxCombinations;
		long runs = sampled ? _options.MaxCombinations : total;
		Dice dice = new(new Seed(_options.Seed).At(_name));
		int[] digits = new int[_radices.Length];

		for (long run = 0; run < runs; run++)
		{
			Decode(sampled ? -1 : run, digits, dice);
			CheckCombination(digits);
		}

		ReportUnreached(sampled);
		ReportEmptySlots();

		return [.. _issues.Values];
	}

	private long Total()
	{
		long total = 1;

		foreach (int radix in _radices)
		{
			total = Math.Min(total * radix, long.MaxValue / 1024);
		}

		return total;
	}

	private void Decode(long run, int[] digits, Dice dice)
	{
		long rest = run;

		for (int i = 0; i < digits.Length; i++)
		{
			digits[i] = run < 0 ? dice.Range(0, _radices[i]) : (int)(rest % _radices[i]);
			rest /= _radices[i];
		}
	}

	private void CheckCombination(int[] digits)
	{
		for (int i = 0; i < _dimensions.Count; i++)
		{
			_dimensions[i].Apply(digits[i], _values);
		}

		Array.Copy(digits, _dimensions.Count, _forced, 0, _forced.Length);
		string output = _template.RenderForCheck(_values, _forced, _hits);

		foreach ((string code, string message) in CheckLint.Lint(output, _literalChars))
		{
			Record(code, message, Describe(digits), output);
		}

		foreach (string gap in _values.TakeGaps())
		{
			Record(
				"C009",
				$"{gap} renders nothing for a noun without the Gender or Plural its language needs",
				Describe(digits),
				output
			);
		}
	}

	private string Describe(int[] digits)
	{
		IEnumerable<string> dims = _dimensions.Select(
			(dimension, i) => dimension.Describe(digits[i])
		);
		IEnumerable<string> choices = _forced.Select(
			(_, i) => $"choice#{i}={digits[_dimensions.Count + i]}"
		);

		return string.Join(", ", dims.Concat(choices));
	}

	private void Record(string code, string message, string input, string output)
	{
		string key = $"{code}|{message}";

		_issues[key] = _issues.TryGetValue(key, out TemplateCheckIssue? existing)
			? existing with
			{
				Count = existing.Count + 1,
			}
			: new TemplateCheckIssue(_name, code, message, input, output, 1);
	}

	private void ReportUnreached(bool sampled)
	{
		if (sampled)
		{
			return;
		}

		for (int i = 0; i < _hits.Length; i++)
		{
			if (!_hits[i])
			{
				BranchInfo branch = _template.Program.Branches[i];
				Record(
					"C007",
					$"the branch {{{branch.Description}}} at line {branch.Line} is never reached by any input",
					"(no input reaches it)",
					string.Empty
				);
			}
		}
	}

	private void ReportEmptySlots()
	{
		if (!_options.ReportEmptySlots)
		{
			return;
		}

		foreach (DimKey key in _template.Program.Unguarded)
		{
			CheckDimension? dimension = _dimensions.FirstOrDefault(d => d.Key == key);

			if (dimension is { IsText: true })
			{
				Record(
					"C008",
					$"{{{dimension.Label}}} may be empty, but it is not inside an optional [ ]",
					$"{dimension.Label}=\"\"",
					string.Empty
				);
			}
		}
	}
}
