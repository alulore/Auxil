using System.Text.Json.Nodes;

namespace Auxil.Saves;

/// <summary>What <see cref="SchemaAdapter.Upgrade" /> gives back.</summary>
/// <param name="Json">A new object at the current version, with the schema and version at the top.</param>
/// <param name="From">The version it had before. It is the current version when nothing had to be done.</param>
[PublicAPI]
public sealed record SchemaUpgrade(JsonObject Json, int From);
