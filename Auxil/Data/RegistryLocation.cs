namespace Auxil.Data;

/// <summary>A place in a data file, for messages. Line and column count from 1; a column counts characters, not bytes.</summary>
/// <param name="File">The file, written with <c>/</c> and starting with the folder that was loaded.</param>
/// <param name="Line">The line, from 1, or 0 when the message is about the whole file or folder.</param>
/// <param name="Column">The column, from 1, or 0 when the message is about the whole file or folder.</param>
[PublicAPI]
public readonly record struct RegistryLocation(string File, int Line, int Column)
{
	/// <summary>Writes <c>file:line:column</c>, or only the file when there is no line.</summary>
	public override string ToString() => Line == 0 ? File : $"{File}:{Line}:{Column}";
}
