namespace Auxil.Saves;

/// <summary>What <see cref="SafeFile.Read{T}" /> found.</summary>
/// <param name="Value">What was read.</param>
/// <param name="IsBackup">
/// Whether it came from the backup, because the file itself was damaged or missing. The backup is one save older, so
/// you may want to tell the player.
/// </param>
/// <typeparam name="T">What the file holds.</typeparam>
[PublicAPI]
public sealed record SafeFileContent<T>(T Value, bool IsBackup);
