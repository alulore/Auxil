namespace Auxil.Language;

/// <summary>The text between two items of a list, for each position in the list.</summary>
/// <param name="Start">Between the first and the second item of a list of three or more.</param>
/// <param name="Middle">Between two middle items.</param>
/// <param name="End">Between the last two items of a list of three or more.</param>
/// <param name="Two">Between the items of a list of two.</param>
internal readonly record struct ListPattern(string Start, string Middle, string End, string Two);
