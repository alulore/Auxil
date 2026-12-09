using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Auxil.Common;

namespace Auxil.Data;

/// <summary>The System.Text.Json settings and id lookup used to read definitions.</summary>
internal static class RegistryJson
{
	internal static JsonSerializerOptions CreateOptions(RegistryOptions options) =>
		new()
		{
			TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			PropertyNameCaseInsensitive = true,
			ReadCommentHandling = JsonCommentHandling.Skip,
			AllowTrailingCommas = true,
			UnmappedMemberHandling = options.AllowUnknownProperties
				? JsonUnmappedMemberHandling.Skip
				: JsonUnmappedMemberHandling.Disallow,
			Converters = { new JsonStringEnumConverter() },
		};

	internal static Func<T, Id<T>> IdReader<T>(JsonSerializerOptions options)
		where T : notnull
	{
		JsonPropertyInfo? property = options
			.GetTypeInfo<T>()
			.Properties.FirstOrDefault(candidate =>
				candidate.Name == "id"
				&& candidate.PropertyType == typeof(Id<T>)
				&& candidate.Get is not null
			);

		return property?.Get is { } getter
			? definition => getter(definition) is Id<T> id ? id : default
			: throw new InvalidOperationException(
				$"{typeof(T).Name} needs a readable property named 'id' of type Id<{typeof(T).Name}> to be loaded into a registry."
			);
	}

	internal static DefinitionInfo Info<T>(JsonSerializerOptions options)
		where T : notnull =>
		new(
			Id<T>.Kind,
			typeof(T).FullName ?? typeof(T).Name,
			[
				.. options
					.GetTypeInfo<T>()
					.Properties.Select(property => property.Name)
					.Order(StringComparer.Ordinal),
			]
		);
}
