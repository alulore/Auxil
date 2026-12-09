using System.Text;
using Auxil.Data;

namespace Auxil.Tests.Data;

/// <summary>A temporary folder of data files for one test.</summary>
internal sealed class RegistryFolder : IDisposable
{
	public RegistryFolder()
	{
		Root = Path.Combine(Path.GetTempPath(), $"auxil-registry-{Guid.NewGuid():N}");
		Directory.CreateDirectory(Root);
	}

	public string Root { get; }

	public string Display => Root.Replace('\\', '/');

	public string Name(string relativePath) => $"{Display}/{relativePath}";

	public void Write(string relativePath, string text) =>
		WriteBytes(relativePath, new UTF8Encoding(false).GetBytes(text));

	public void WriteBytes(string relativePath, byte[] bytes)
	{
		string path = Path.Combine(Root, relativePath);
		Directory.CreateDirectory(Path.GetDirectoryName(path) ?? Root);
		File.WriteAllBytes(path, bytes);
	}

	public void Delete(string relativePath) => File.Delete(Path.Combine(Root, relativePath));

	public RegistryLoadResult<T> Load<T>(RegistryOptions? options = null)
		where T : notnull => Registry<T>.Load(Root, options);

	public string[] ErrorTexts<T>(RegistryOptions? options = null)
		where T : notnull =>
		[
			.. Load<T>(options)
				.Errors.Select(error =>
					error.ToString().Replace(Display + "/", "", StringComparison.Ordinal)
				),
		];

	public void Dispose() => Directory.Delete(Root, true);
}
