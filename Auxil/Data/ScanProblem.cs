namespace Auxil.Data;

/// <summary>A problem with the shape of a file, found before any definition is read.</summary>
/// <param name="Offset">The byte offset of the problem.</param>
/// <param name="Message">What is wrong.</param>
internal readonly record struct ScanProblem(long Offset, string Message);
