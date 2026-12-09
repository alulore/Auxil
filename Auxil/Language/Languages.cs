using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>The supported languages. All of them are immutable and thread-safe.</summary>
[PublicAPI]
public static class Languages
{
	/// <summary>English (<c>en</c>).</summary>
	public static English English { get; } = new();

	/// <summary>French (<c>fr</c>).</summary>
	public static French French { get; } = new();

	/// <summary>German (<c>de</c>).</summary>
	public static German German { get; } = new();

	/// <summary>Russian (<c>ru</c>).</summary>
	public static Russian Russian { get; } = new();

	/// <summary>Greek (<c>el</c>).</summary>
	public static Greek Greek { get; } = new();

	/// <summary>Japanese (<c>ja</c>).</summary>
	public static Japanese Japanese { get; } = new();

	/// <summary>Korean (<c>ko</c>).</summary>
	public static Korean Korean { get; } = new();

	/// <summary>Chinese (<c>zh</c>), spelled with the CLDR rules for Chinese in general.</summary>
	public static Chinese Chinese { get; } = new();

	/// <summary>Every supported language.</summary>
	public static IReadOnlyList<ILanguage> All { get; } =
	[English, French, German, Russian, Greek, Japanese, Korean, Chinese];

	/// <summary>
	/// Finds a language by code. Case does not matter, and a region or script is ignored:
	/// <c>"en-GB"</c> is English and <c>"zh-Hans"</c> is Chinese.
	/// </summary>
	/// <param name="code">The language code.</param>
	/// <exception cref="ArgumentException">The code is not a supported language.</exception>
	public static ILanguage Get(string code) =>
		TryGet(code, out ILanguage? language)
			? language
			: throw new ArgumentException($"Unsupported language '{code}'.", nameof(code));

	/// <summary>Like <see cref="Get" />, but returns false instead of throwing.</summary>
	/// <param name="code">The language code.</param>
	/// <param name="language">The language when found.</param>
	public static bool TryGet(string? code, [NotNullWhen(true)] out ILanguage? language)
	{
		language = null;

		if (string.IsNullOrWhiteSpace(code))
		{
			return false;
		}

		ReadOnlySpan<char> trimmed = code.AsSpan().Trim();
		int end = trimmed.IndexOfAny('-', '_');
		ReadOnlySpan<char> primary = end < 0 ? trimmed : trimmed[..end];
		foreach (ILanguage candidate in All)
		{
			if (primary.Equals(candidate.Code, StringComparison.OrdinalIgnoreCase))
			{
				language = candidate;
				return true;
			}
		}

		return false;
	}
}
