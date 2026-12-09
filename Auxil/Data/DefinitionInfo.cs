namespace Auxil.Data;

/// <summary>What is known about the definition type, to word its errors.</summary>
/// <param name="Kind">The kind name, such as <c>npc</c>.</param>
/// <param name="TypeFullName">The full name of the definition type, as System.Text.Json writes it.</param>
/// <param name="PropertyNames">The JSON property names of the type, sorted.</param>
internal sealed record DefinitionInfo(
	string Kind,
	string TypeFullName,
	IReadOnlyList<string> PropertyNames
);
