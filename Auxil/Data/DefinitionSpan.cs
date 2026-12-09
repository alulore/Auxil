namespace Auxil.Data;

/// <summary>Where one definition object sits in a file, as byte offsets: the start of its <c>{</c> and the end of its <c>}</c>.</summary>
/// <param name="Start">The offset of the opening brace.</param>
/// <param name="End">The offset just after the closing brace.</param>
internal readonly record struct DefinitionSpan(int Start, int End);
