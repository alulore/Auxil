namespace Auxil.Saves;

/// <summary>Why a <see cref="SchemaAdapter" /> cannot read some JSON.</summary>
/// <param name="Code">
/// <c>V001</c>: another kind of file. <c>V002</c>: written by a newer version. <c>V003</c>: older than the oldest
/// version that is still upgraded. <c>V004</c>: the schema or version in it is not valid. <c>V005</c>: not a JSON object.
/// </param>
/// <param name="Message">What is wrong, in plain words.</param>
[PublicAPI]
public sealed record SchemaProblem(string Code, string Message)
{
	/// <summary>The code and the message, such as <c>V002 This 'my-game.save' is version 4, ...</c>.</summary>
	public override string ToString() => $"{Code} {Message}";
}
