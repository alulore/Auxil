namespace Auxil.Templates;

/// <summary>How serious a <see cref="TemplateError" /> is.</summary>
[PublicAPI]
public enum TemplateSeverity
{
	/// <summary>The template cannot be used.</summary>
	Error,

	/// <summary>The template works, but part of it is probably a mistake.</summary>
	Warning,
}
