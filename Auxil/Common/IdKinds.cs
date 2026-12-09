using System.Reflection;

namespace Auxil.Common;

/// <summary>Finds the kind name of an id's label type.</summary>
internal static class IdKinds
{
	internal static string NameOf(Type label)
	{
		IdKindAttribute? attribute = label.GetCustomAttribute<IdKindAttribute>();

		return attribute?.Name ?? label.Name.ToSnakeCase();
	}
}
