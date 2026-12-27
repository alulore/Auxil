namespace Auxil.Tests.Saves;

/// <summary>The current shape of the save in <see cref="SchemaAdapterTests" />.</summary>
internal sealed record BookSave(string Title, IReadOnlyList<string> Tags);
