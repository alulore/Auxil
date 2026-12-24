namespace Auxil.Tests.CodeGeneration.GDScriptTests;

public sealed class GDScriptWarningsTest
{
	[Fact]
	public void AreSkippedWithWarning()
	{
		CodeBuilder<GDScript> gd = new();
		gd.File("container.gd").ClassName("Container").EndFile();
		gd.Model.ShouldNotBeNull().Children.Add(new CodeClass { Name = "Holder" });
		((CodeClass)gd.Model.Children[^1]).Generics.Add(new CodeGenericParameter { Name = "T" });

		string result = gd.Render().Trim();

		result.ShouldBe("class_name Container\n\nclass Holder:\n    pass");
		gd.Warnings.ShouldContain(
			"Generics on class Holder are not supported in GDScript; skipped."
		);

		CodeBuilder<GDScript> gd2 = new();
		gd2.File("mods.gd").EndFile();
		CodeMethod method = new()
		{
			Name = "foo",
			Modifiers = CodeModifier.Public | CodeModifier.Async,
			Body = new CodeBody(),
		};
		method.Body.Statements.Add(new CodeExpressionStatement { Line = "pass" });
		gd2.Model.ShouldNotBeNull().Children.Add(method);

		string result2 = gd2.Render().Trim();
		result2.ShouldBe("func foo():\n    pass");
		gd2.Warnings.ShouldContain("Public modifier is not supported in GDScript; skipped.");
		gd2.Warnings.ShouldContain("Async modifier is not supported in GDScript; skipped.");
	}

	[Fact]
	public void IsSkippedWithWarning()
	{
		CodeBuilder<GDScript> gd = new();
		gd.File("iface.gd").EndFile();
		gd.Model.ShouldNotBeNull().Children.Add(new CodeInterface { Name = "ITest" });

		gd.Render().Trim().ShouldBeEmpty();
		gd.Warnings.ShouldContain("Interfaces are not supported in GDScript; skipped.");

		CodeBuilder<GDScript> gd2 = new();
		gd2.File("func.gd").EndFile();
		gd2.Model.ShouldNotBeNull().Children.Add(new CodeFunction { Name = "helper" });

		gd2.Render().Trim().ShouldBeEmpty();
		gd2.Warnings.ShouldContain(
			"Top-level function 'helper' is not supported in GDScript; skipped. Use Method() instead."
		);

		CodeBuilder<GDScript> gd3 = new();
		gd3.File("imports.gd").EndFile();
		gd3.Model.ShouldNotBeNull().Children.Add(new CodeImport { From = "./types" });
		((CodeImport)gd3.Model.Children[^1]).NamedNames.Add("User");

		gd3.Render().Trim().ShouldBeEmpty();
		gd3.Warnings.ShouldContain("Import './types' is not supported in GDScript; skipped.");
	}
}
