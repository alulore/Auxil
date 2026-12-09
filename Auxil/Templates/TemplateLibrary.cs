using Auxil.Common.Text;

namespace Auxil.Templates;

/// <summary>
/// A named set of templates that share one schema and can insert each other with {>name}. Add the
/// templates, call <see cref="Validate" /> once at load time, and read <see cref="Errors" />.
/// </summary>
[PublicAPI]
public sealed class TemplateLibrary
{
	private readonly List<string> _names = [];
	private readonly Dictionary<string, LibraryEntry> _entries = [];
	private readonly Dictionary<string, Template> _compiled = [];
	private readonly List<TemplateError> _addErrors = [];
	private List<TemplateError> _validationErrors = [];
	private bool _dirty = true;

	/// <summary>Creates an empty library.</summary>
	/// <param name="schema">The names every template in the library may use.</param>
	public TemplateLibrary(TemplateSchema schema)
	{
		ArgumentNullException.ThrowIfNull(schema);

		Schema = schema;
	}

	/// <summary>The schema every template in the library follows.</summary>
	public TemplateSchema Schema { get; }

	/// <summary>The names of the templates added so far, in the order they were added.</summary>
	public IReadOnlyList<string> Names => _names;

	/// <summary>
	/// Every problem found so far: errors and warnings from <see cref="Add" />, plus those from the
	/// last <see cref="Validate" />.
	/// </summary>
	public IReadOnlyList<TemplateError> Errors => [.. _addErrors, .. _validationErrors];

	/// <summary>Parses a template and keeps it. Problems are collected in <see cref="Errors" />, never thrown.</summary>
	/// <param name="name">The template name, used by {>name} and in messages.</param>
	/// <param name="text">The template text.</param>
	public void Add(string name, string text)
	{
		ArgumentNullException.ThrowIfNull(name);
		ArgumentNullException.ThrowIfNull(text);

		_dirty = true;

		if (!TemplateSyntax.IsTemplateName(name))
		{
			_addErrors.Add(
				Library(
					"T037",
					$"\"{name}\" is not a valid template name; use letters, digits, _, . and -"
				)
			);

			return;
		}

		if (_entries.ContainsKey(name))
		{
			_addErrors.Add(Library("T038", $"a template named {name} was already added"));

			return;
		}

		Diagnostics diagnostics = new(text, name);
		List<Node> nodes = TemplateParser.Parse(text, Schema, diagnostics, true);
		List<TemplateError> found = Template.Order([.. diagnostics.Errors]);
		_addErrors.AddRange(found);
		_entries[name] = new LibraryEntry(name, nodes, found);
		_names.Add(name);
	}

	/// <summary>
	/// Checks the whole library: resolves every {>snippet}, finds unknown snippets and cycles, and
	/// warns about schema slots that no template uses.
	/// </summary>
	/// <returns>Every problem found, as in <see cref="Errors" />.</returns>
	public IReadOnlyList<TemplateError> Validate()
	{
		if (_dirty)
		{
			Rebuild();
			_dirty = false;
		}

		return Errors;
	}

	/// <summary>Gets a template with its snippets inserted, validating the library first if needed.</summary>
	/// <param name="name">The template name.</param>
	/// <exception cref="KeyNotFoundException">No template has that name.</exception>
	/// <exception cref="TemplateException">The template has errors.</exception>
	public Template Get(string name)
	{
		ArgumentNullException.ThrowIfNull(name);

		Validate();

		if (_compiled.TryGetValue(name, out Template? template))
		{
			return template;
		}

		if (!_entries.ContainsKey(name))
		{
			string? close = Suggest.Closest(name, _names);

			throw new KeyNotFoundException(
				close is null
					? $"The library has no template {name}."
					: $"The library has no template {name}. Did you mean {close}?"
			);
		}

		throw new TemplateException([.. Errors.Where(error => error.Source == name)]);
	}

	internal bool TryGet(
		string name,
		[System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Template? template
	)
	{
		Validate();

		return _compiled.TryGetValue(name, out template);
	}

	private static TemplateError Library(string code, string message) =>
		new(TemplateSeverity.Error, code, message, null, 0, 0);

	private static IEnumerable<Node> Snippets(IEnumerable<Node> nodes) =>
		nodes.SelectMany(node =>
			(node.Kind == NodeKind.Snippet ? [node] : Enumerable.Empty<Node>())
				.Concat(Snippets(node.Children))
				.Concat(Snippets(node.Options.SelectMany(option => option)))
				.Concat(Snippets(node.Branches.SelectMany(branch => branch.Body)))
		);

	private void Rebuild()
	{
		_validationErrors = [];
		_compiled.Clear();

		foreach (LibraryEntry entry in _entries.Values)
		{
			entry.Broken = entry.ParseFailed;
			entry.InCycle = false;
		}

		FindUnknownSnippets();
		FindCycles();
		PropagateBroken();
		CompileAll();
		WarnUnused();
		_validationErrors =
		[
			.. _validationErrors
				.OrderBy(error =>
					error.Source is null ? int.MaxValue : _names.IndexOf(error.Source)
				)
				.ThenBy(error => error.Line)
				.ThenBy(error => error.Column),
		];
	}

	private void FindUnknownSnippets()
	{
		foreach (LibraryEntry entry in _entries.Values.Where(entry => !entry.ParseFailed))
		{
			foreach (
				Node snippet in Snippets(entry.Nodes)
					.Where(node => !_entries.ContainsKey(node.Text))
			)
			{
				string? close = Suggest.Closest(snippet.Text, _names);
				string message = close is null
					? $"unknown snippet {{>{snippet.Text}}}"
					: $"unknown snippet {{>{snippet.Text}}}. Did you mean {{>{close}}}?";
				_validationErrors.Add(
					new TemplateError(
						TemplateSeverity.Error,
						"T023",
						message,
						entry.Name,
						snippet.Line,
						snippet.Column
					)
				);
				entry.Broken = true;
			}
		}
	}

	private void FindCycles()
	{
		HashSet<string> done = [];
		HashSet<string> reported = [];

		foreach (LibraryEntry entry in _entries.Values.Where(entry => !entry.ParseFailed))
		{
			Visit(entry, [], done, reported);
		}
	}

	private void Visit(
		LibraryEntry entry,
		List<string> path,
		HashSet<string> done,
		HashSet<string> reported
	)
	{
		if (done.Contains(entry.Name))
		{
			return;
		}

		path.Add(entry.Name);

		foreach (Node snippet in Snippets(entry.Nodes))
		{
			if (!_entries.TryGetValue(snippet.Text, out LibraryEntry? target) || target.ParseFailed)
			{
				continue;
			}

			int at = path.IndexOf(target.Name);

			if (at >= 0)
			{
				ReportCycle(path.Skip(at).Append(target.Name).ToList(), entry, snippet, reported);
			}
			else
			{
				Visit(target, path, done, reported);
			}
		}

		path.RemoveAt(path.Count - 1);
		done.Add(entry.Name);
	}

	private void ReportCycle(
		List<string> cycle,
		LibraryEntry entry,
		Node snippet,
		HashSet<string> reported
	)
	{
		string key = string.Join(",", cycle.Distinct().Order(StringComparer.Ordinal));

		foreach (string name in cycle)
		{
			_entries[name].Broken = true;
			_entries[name].InCycle = true;
		}

		if (reported.Add(key))
		{
			_validationErrors.Add(
				new TemplateError(
					TemplateSeverity.Error,
					"T024",
					$"snippets form a cycle: {string.Join(" -> ", cycle)}",
					entry.Name,
					snippet.Line,
					snippet.Column
				)
			);
		}
	}

	private void PropagateBroken()
	{
		bool changed = true;

		while (changed)
		{
			changed = false;

			foreach (LibraryEntry entry in _entries.Values.Where(entry => !entry.Broken))
			{
				Node? bad = Snippets(entry.Nodes)
					.FirstOrDefault(node => _entries[node.Text].Broken);

				if (bad is not null)
				{
					_validationErrors.Add(
						new TemplateError(
							TemplateSeverity.Error,
							"T036",
							$"{{>{bad.Text}}} has errors, so {entry.Name} cannot be built",
							entry.Name,
							bad.Line,
							bad.Column
						)
					);
					entry.Broken = true;
					changed = true;
				}
			}
		}
	}

	private void CompileAll()
	{
		foreach (LibraryEntry entry in _entries.Values.Where(entry => !entry.InCycle))
		{
			List<TemplateError> found = [];
			TemplateProgram program = TemplateCompiler.Compile(
				entry.Nodes,
				entry.Name,
				entry.Name,
				Resolve,
				found
			);
			_validationErrors.AddRange(found);

			if (!entry.Broken && !found.Any(error => error.Severity == TemplateSeverity.Error))
			{
				IReadOnlyList<TemplateError> warnings = [.. entry.ParseErrors.Concat(found)];
				_compiled[entry.Name] = new Template(program, Schema, entry.Name, warnings);
			}
		}
	}

	private List<Node>? Resolve(string name) =>
		_entries.TryGetValue(name, out LibraryEntry? entry) && !entry.InCycle ? entry.Nodes : null;

	private void WarnUnused()
	{
		if (
			_compiled.Count == 0
			|| _addErrors
				.Concat(_validationErrors)
				.Any(error => error.Severity == TemplateSeverity.Error)
		)
		{
			return;
		}

		HashSet<int> used =
		[
			.. _compiled
				.Values.SelectMany(template => template.Program.Dims)
				.Select(dim => dim.Slot),
		];

		foreach (SlotInfo slot in Schema.SlotList.Where(slot => !used.Contains(slot.Id)))
		{
			_validationErrors.Add(
				new TemplateError(
					TemplateSeverity.Warning,
					"T025",
					$"the schema slot {slot.Name} is not used by any template",
					null,
					0,
					0
				)
			);
		}
	}
}
