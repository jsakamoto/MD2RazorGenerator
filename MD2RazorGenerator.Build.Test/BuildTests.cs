using Mono.Cecil;
using Toolbelt;
using Toolbelt.Diagnostics;

namespace MD2RazorGenerator.Build.Test;

[Parallelizable(ParallelScope.Children)]
public class BuildTests
{
    public class TestContext : IDisposable
    {
        public string TestProjectDir { get; }
        public WorkDirectory WorkDir { get; }
        public string AssemblyPath { get; }
        public TestContext(string targetFramework)
        {
            this.TestProjectDir = FileIO.FindContainerDirToAncestor("MD2RazorGenerator.Build.Test.csproj");
            this.WorkDir = new WorkDirectory(baseDir: Path.Combine([this.TestProjectDir, "bin", "Debug"]));
            this.AssemblyPath = Path.Combine(this.WorkDir, "bin", "Debug", targetFramework, "Project01.dll");
            FileIO.XcopyDir(
                srcDir: Path.Combine([this.TestProjectDir, "Fixtures", "SampleProjects", "Project01"]),
                dstDir: this.WorkDir,
                predicate: arg => arg.Name is not "bin" and not "obj");
        }

        public XProcess Start(string filename, string arguments) => XProcess.Start(filename, arguments, this.WorkDir);

        public void Dispose() => this.WorkDir.Dispose();
    }

    public static IEnumerable<object[]> TargetFrameworks { get; } = [
        ["net8.0"],
        ["net9.0"],
        ["net10.0"],
        ["net11.0"],
    ];

    [TestCaseSource(nameof(TargetFrameworks))]
    public async Task Specify_BaseClass_Test(string targetFramework)
    {
        using var testContext = new TestContext(targetFramework);

        using var build = testContext.Start("dotnet", $"build -f {targetFramework} -p MD2RazorDefaultBaseClass=CustomComponentBase");
        await build.WaitForExitAsync();
        build.ExitCode.Is(0, build.Output);

        using var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath);
        using var module = assembly.MainModule;

        module.GetType("Project01.Welcome")
            .IsNotNull("The type 'Project01.Welcome' was not found in the assembly.")
            .BaseType.IsNotNull("The type 'Project01.Welcome' does not have a base type.")
            .FullName.Is("Project01.Components.CustomComponentBase");
    }

    [TestCaseSource(nameof(TargetFrameworks))]
    public async Task Change_BaseClass_from_Default_to_Custom_Test(string targetFramework)
    {
        using var testContext = new TestContext(targetFramework);

        using (var build = await testContext.Start("dotnet", $"build -f {targetFramework}").WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        using (var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath))
        {
            using var module = assembly.MainModule;
            module.GetType("Project01.Welcome")
                .IsNotNull("The type 'Project01.Welcome' was not found in the assembly.")
                .BaseType.IsNotNull("The type 'Project01.Welcome' does not have a base type.")
                .FullName.Is("Microsoft.AspNetCore.Components.ComponentBase");
        }

        using (var build = await XProcess.Start("dotnet", "build -p MD2RazorDefaultBaseClass=CustomComponentBase", testContext.WorkDir).WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        using (var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath))
        {
            using var module = assembly.MainModule;
            module.GetType("Project01.Welcome")
                .IsNotNull("The type 'Project01.Welcome' was not found in the assembly.")
                .BaseType.IsNotNull("The type 'Project01.Welcome' does not have a base type.")
                .FullName.Is("Project01.Components.CustomComponentBase");
        }
    }

    [TestCaseSource(nameof(TargetFrameworks))]
    public async Task Change_BaseClass_from_Custom_to_Default_Test(string targetFramework)
    {
        using var testContext = new TestContext(targetFramework);

        using (var build = await testContext.Start("dotnet", $"build -f {targetFramework} -p MD2RazorDefaultBaseClass=CustomComponentBase").WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        using (var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath))
        {
            using var module = assembly.MainModule;
            module.GetType("Project01.Welcome")
                .IsNotNull("The type 'Project01.Welcome' was not found in the assembly.")
                .BaseType.IsNotNull("The type 'Project01.Welcome' does not have a base type.")
                .FullName.Is("Project01.Components.CustomComponentBase");
        }

        using (var build = await XProcess.Start("dotnet", "build", testContext.WorkDir).WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        using (var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath))
        {
            using var module = assembly.MainModule;
            module.GetType("Project01.Welcome")
                .IsNotNull("The type 'Project01.Welcome' was not found in the assembly.")
                .BaseType.IsNotNull("The type 'Project01.Welcome' does not have a base type.")
                .FullName.Is("Microsoft.AspNetCore.Components.ComponentBase");
        }
    }

    [TestCaseSource(nameof(TargetFrameworks))]
    public async Task Clean_Test(string targetFramework)
    {
        // Given
        using var testContext = new TestContext(targetFramework);
        var generatedFilePath = Path.Combine(testContext.WorkDir, "obj", "Debug", targetFramework, "md2razor", "Welcome.md.g.cs");

        using (var build = await testContext.Start("dotnet", $"build -f {targetFramework}").WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        File.Exists(generatedFilePath).IsTrue("The generated file should be generated after build, but it was not.");

        // When
        using (var clean = await XProcess.Start("dotnet", "clean", testContext.WorkDir).WaitForExitAsync())
            clean.ExitCode.Is(0, clean.Output);

        // Then
        File.Exists(generatedFilePath).IsFalse("The generated file should be deleted after clean, but it was not.");
    }

    [TestCaseSource(nameof(TargetFrameworks))]
    public async Task Move_FileLocation_Test(string targetFramework)
    {
        // Given
        using var testContext = new TestContext(targetFramework);
        using (var build = await testContext.Start("dotnet", $"build -f {targetFramework}").WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        using (var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath))
        {
            using var module = assembly.MainModule;
            module.GetType("Project01.Welcome").IsNotNull("The type 'Project01.Welcome' was not found in the assembly.");
            module.GetType("Project01.Pages.Welcome").IsNull("The type 'Project01.Pages.Welcome' should not be found in the assembly, but it was.");
        }

        // When
        var oldPathOfWelcomeMd = Path.Combine(testContext.WorkDir, "Welcome.md");
        var newPathOfWelcomeMd = Path.Combine(testContext.WorkDir, "Pages", "Welcome.md");
        File.Move(oldPathOfWelcomeMd, newPathOfWelcomeMd);

        using (var build = await testContext.Start("dotnet", $"build -f {targetFramework}").WaitForExitAsync())
            build.ExitCode.Is(0, build.Output);

        // Then
        using (var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath))
        {
            using var module = assembly.MainModule;
            module.GetType("Project01.Pages.Welcome").IsNotNull("The type 'Project01.Pages.Welcome' was not found in the assembly.");
            module.GetType("Project01.Welcome").IsNull("The type 'Project01.Welcome' should not be found in the assembly, but it was.");
        }
    }

    [TestCaseSource(nameof(TargetFrameworks))]
    public async Task Has_Markdowns_with_SameName_in_DifferentDir_Test(string targetFramework)
    {
        // Given
        using var testContext = new TestContext(targetFramework);
        Directory.CreateDirectory(Path.Combine(testContext.WorkDir, "AnotherDir"));
        File.Copy(
            Path.Combine(testContext.WorkDir, "Welcome.md"),
            Path.Combine(testContext.WorkDir, "AnotherDir", "Welcome.md"));
        File.ReadAllText(Path.Combine(testContext.WorkDir, "AnotherDir", "Welcome.md")).Trim().Is("# Hello, World!");

        // When
        using var build = await testContext.Start("dotnet", $"build -f {targetFramework}").WaitForExitAsync();
        build.ExitCode.Is(0, build.Output);

        // Then: There should be two types with the same name in different namespaces
        using var assembly = AssemblyDefinition.ReadAssembly(testContext.AssemblyPath);
        using var module = assembly.MainModule;
        module.GetType("Project01.Welcome").IsNotNull("The type 'Project01.Welcome' should exist in the assembly, but it was not found.");
        module.GetType("Project01.AnotherDir.Welcome").IsNotNull("The type 'Project01.AnotherDir.Welcome' should exist in the assembly, but it was not found.");
    }
}
