namespace Auxil.Templates;

internal static class TemplateTransforms
{
	internal static string Capitalize(string value)
	{
		if (value.Length == 0 || !char.IsLower(value[0]))
		{
			return value;
		}

		return string.Create(value.Length, value, static (span, text) =>
		{
			text.AsSpan().CopyTo(span);
			span[0] = char.ToUpperInvariant(text[0]);
		});
	}
}
