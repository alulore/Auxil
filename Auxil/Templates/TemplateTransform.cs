namespace Auxil.Templates;

/// <summary>Changes a slot's text while a template renders.</summary>
/// <param name="value">The text so far.</param>
/// <param name="args">The arguments written in the template, as text.</param>
/// <returns>The changed text.</returns>
[PublicAPI]
public delegate string TemplateTransform(string value, ReadOnlySpan<string> args);
