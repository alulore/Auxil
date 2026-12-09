using System.Numerics;

namespace Auxil.Randomness;

/// <summary>Integer-only mixing functions shared by seeds and dice. Outputs never change.</summary>
internal static class Mix
{
	internal const ulong GAMMA = 0x9E3779B97F4A7C15;

	private const ulong FNV_OFFSET = 14695981039346656037;
	private const ulong FNV_PRIME = 1099511628211;
	private const ulong NUMBER_SALT = 0xD1B54A32D192ED03;

	internal static ulong Finalize(ulong z)
	{
		unchecked
		{
			z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
			z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
			return z ^ (z >> 31);
		}
	}

	internal static ulong Draw(ulong seed, ulong position) =>
		unchecked(Finalize(seed + ((position + 1) * GAMMA)));

	internal static ulong HashText(string text)
	{
		ulong hash = FNV_OFFSET;

		foreach (char c in text)
		{
			hash ^= c;
			hash = unchecked(hash * FNV_PRIME);
		}

		return Finalize(hash ^ (ulong)text.Length);
	}

	internal static ulong PartOfNumber(long value) =>
		Finalize(unchecked((ulong)value) ^ NUMBER_SALT);

	internal static ulong PartOfText(string text) => HashText(text);

	internal static ulong Combine(ulong seed, ulong part) =>
		Finalize(BitOperations.RotateLeft(seed, 17) ^ part);
}
