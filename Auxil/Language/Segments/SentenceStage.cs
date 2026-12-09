namespace Auxil.Language.Segments;

/// <summary>Where a sentence walk is relative to a sentence terminator.</summary>
internal enum SentenceStage : byte
{
	/// <summary>Not after a terminator.</summary>
	None,

	/// <summary>After a terminator and any closing punctuation: SATerm Close*.</summary>
	Terminated,

	/// <summary>After a terminator, closing punctuation and at least one space: SATerm Close* Sp+.</summary>
	Spaced,
}
