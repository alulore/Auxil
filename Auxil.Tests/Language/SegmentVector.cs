namespace Auxil.Tests.Language;

/// <summary>One line of an official Unicode break test file.</summary>
/// <param name="Line">The line number in the test file.</param>
/// <param name="Text">The text.</param>
/// <param name="Boundaries">The UTF-16 offsets of every boundary, including 0 and the end.</param>
internal sealed record SegmentVector(int Line, string Text, int[] Boundaries);
