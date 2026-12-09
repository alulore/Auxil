namespace Auxil.Data;

/// <summary>A System.Text.Json failure that was understood: what is wrong in our words, a hint, and whether it belongs at the start of the definition.</summary>
/// <param name="Message">What is wrong.</param>
/// <param name="Hint">Extra help, or null.</param>
/// <param name="AtDefinitionStart">Whether the position is the definition itself, not a token in it.</param>
internal sealed record JsonFriendlyMessage(string Message, string? Hint, bool AtDefinitionStart);
