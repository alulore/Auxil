namespace Auxil.Tests.CodeGeneration;

/// <summary>
/// The golden sample is compiled into this test project, so output that is not valid C# breaks the build.
/// </summary>
public sealed class GeneratedSourceTest
{
	[Fact]
	public void CSharpTryCatchOutputMatchesTheCompiledGolden()
	{
		CodeBuilder<CSharp> code = new();
		code.File("TryCatchSample.g.cs")
			.Namespace("Auxil.Tests.CodeGeneration.Samples")
			.Class("TryCatchSample")
			.Public()
			.Static()
			.Method("Run")
			.Public()
			.Static()
			.Body(body =>
				body.Try(tryBody => tryBody.Throw("new System.InvalidOperationException()"))
					.Catch("System.InvalidOperationException", "error", catchBody =>
						catchBody.Line("System.Console.WriteLine(error);")
					)
					.Catch(catchBody => catchBody.Line("System.Console.WriteLine(\"fallback\");"))
					.Finally(finallyBody => finallyBody.Line("System.GC.KeepAlive(\"cleanup\");"))
			)
			.EndMethod()
			.EndClass()
			.EndNamespace()
			.EndFile();

		string golden = File.ReadAllText(
			Path.Combine(
				AppContext.BaseDirectory,
				"CodeGeneration",
				"Samples",
				"TryCatchSample.g.cs"
			)
		);

		Normalize(code.Render()).ShouldBe(Normalize(golden));
	}

	private static string Normalize(string text) => text.ReplaceLineEndings("\n").TrimEnd();
}
