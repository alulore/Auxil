namespace Auxil.Tests.CodeGeneration.GDScriptTests;

public sealed class RenderGuardTest
{
	[Fact]
	public void FileThrows()
	{
		CodeBuilder<GDScript> gd = new();
		gd.File("a.gd");
		Should
			.Throw<CodeBuilderException>(() => gd.File("b.gd"))
			.Message.ShouldBe("A file is already open.");

		CodeBuilder<GDScript> gd2 = new();
		Should
			.Throw<CodeBuilderException>(gd2.Render)
			.Message.ShouldBe("No file open. Call File() first.");
	}

	[Fact]
	public void RenderWhileFileOpenThrows()
	{
		CodeBuilder<GDScript> gd = new();
		gd.File("a.gd");
		Should
			.Throw<CodeBuilderException>(gd.Render)
			.Message.ShouldBe("File is still open. Call EndFile() before rendering.");
	}
}
