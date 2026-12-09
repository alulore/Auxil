namespace Auxil.Data;

/// <summary>
/// The outcome of loading a folder: either the registry, or every error that was found. Nothing is
/// half-loaded: with any error there is no registry.
/// </summary>
/// <typeparam name="T">The definition type.</typeparam>
[PublicAPI]
public sealed class RegistryLoadResult<T>
	where T : notnull
{
	internal RegistryLoadResult(Registry<T>? registry, IReadOnlyList<RegistryError> errors)
	{
		Registry = registry;
		Errors = errors;
	}

	/// <summary>The registry when there were no errors; otherwise null.</summary>
	public Registry<T>? Registry { get; }

	/// <summary>Every error, ordered by file, line and column. Empty on success.</summary>
	public IReadOnlyList<RegistryError> Errors { get; }

	/// <summary>Whether everything loaded without errors.</summary>
	[System.Diagnostics.CodeAnalysis.MemberNotNullWhen(true, nameof(Registry))]
	public bool IsSuccess => Registry is not null;

	internal static RegistryLoadResult<T> Failed(RegistryLocation location, string message) =>
		new(null, [new RegistryError(location, message)]);

	/// <summary>Writes one error per line, or <c>ok</c>.</summary>
	public override string ToString() =>
		IsSuccess
			? "ok"
			: string.Join(Environment.NewLine, Errors.Select(error => error.ToString()));
}
