namespace Auxil.Collections;

/// <summary>
/// Identifies one item that was added to a <see cref="Timeline{T}" />, so it can be cancelled. Handles are
/// numbered by the timeline that made them: only use one with the timeline it came from. A handle stays
/// valid after the timeline is saved and loaded.
/// </summary>
/// <param name="Sequence">The number of the add that made this handle, counting from 0.</param>
[PublicAPI]
public readonly record struct TimelineHandle(long Sequence);
