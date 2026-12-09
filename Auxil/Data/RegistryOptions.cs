namespace Auxil.Data;

/// <summary>How data files are read.</summary>
[PublicAPI]
public sealed record RegistryOptions
{
	/// <summary>Whether a property that the definition type does not have is ignored. By default it is an error, which catches typos such as <c>agee</c>.</summary>
	public bool AllowUnknownProperties { get; init; }

	/// <summary>How long a watched folder must stay quiet before it is reloaded.</summary>
	public TimeSpan Debounce { get; init; } = TimeSpan.FromMilliseconds(100);
}
