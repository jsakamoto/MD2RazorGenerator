using Toolbelt.Blazor.MD2Razor;
using Toolbelt.Blazor.MD2Razor.Internals;

namespace MD2RazorGenerator.Test;

public class MD2RazorTests
{
    private static string NormalizePath(string path) => string.Join(Path.DirectorySeparatorChar, path.Split('/'));

    private static readonly GlobalOptions _globalOptions = new(
        rootNamespace: "Toolbelt.Samples",
        projectDir: NormalizePath("/home/user/projects/sample001/"),
        defaultBaseClass: "global::Microsoft.AspNetCore.Components.ComponentBase"
    );

    [Test]
    public void GenerateNamespaceFromPath_RootPath_Test()
    {
        // Given
        var markdownPath = NormalizePath("/home/user/projects/sample001/001.md");

        // When
        var generatedNamespace = MD2Razor.GenerateNamespaceFromPath(markdownPath, _globalOptions);

        // Then
        generatedNamespace.Is("Toolbelt.Samples");
    }

    [Test]
    public void GenerateNamespaceFromPath_SubPath_Test()
    {
        // Given
        var markdownPath = NormalizePath("/home/user/projects/sample001/Pages/001.md");

        // When
        var generatedNamespace = MD2Razor.GenerateNamespaceFromPath(markdownPath, _globalOptions);

        // Then
        generatedNamespace.Is("Toolbelt.Samples.Pages");
    }

    [Test]
    public void GenerateNamespaceFromPath_with_InvalidChars_Test()
    {
        // Given
        var markdownPath = NormalizePath("/home/user/projects/sample001/Posts/2025+01/Jan@Sapporo/001.md");

        // When
        var generatedNamespace = MD2Razor.GenerateNamespaceFromPath(markdownPath, _globalOptions);

        // Then
        generatedNamespace.Is("Toolbelt.Samples.Posts._2025_01.Jan_Sapporo");
    }

    [Test]
    public void GenerateCode_CodeBlock_without_Component_Test()
    {
        // Given
        var markdownPath = NormalizePath("/home/user/projects/sample001/001.md");
        var markdownText = "```csharp\nvar x = 1;\n```\n";

        // When
        var generatedCode = new MD2Razor().GenerateCode(markdownPath, markdownText, [], _globalOptions);

        // Then, the code block stays in the markup content as Markdig renders it.
        generatedCode.Contains("__builder.AddMarkupContent(0, @\"<pre><code class=\"\"language-csharp\"\">var x = 1;\n</code></pre>").IsTrue(generatedCode);
        generatedCode.Contains("OpenComponent").IsFalse(generatedCode);
    }

    [Test]
    public void GenerateCode_CodeBlock_with_Component_CRLF_Test()
    {
        // Given
        var markdownPath = NormalizePath("/home/user/projects/sample001/001.md");
        var markdownText = "```csharp\r\nvar x = 1;\r\n\r\nvar y = 2;\r\n```\r\n";
        var globalOptions = new GlobalOptions(_globalOptions.RootNamespace, _globalOptions.ProjectDir, _globalOptions.DefaultBaseClass, codeBlockComponent: "Foo.CodeBlock");

        // When
        var generatedCode = new MD2Razor().GenerateCode(markdownPath, markdownText, [], globalOptions);

        // Then, the code text is passed with LF line breaks and without a trailing line break.
        generatedCode.Contains("__builder.OpenComponent<Foo.CodeBlock>(").IsTrue(generatedCode);
        generatedCode.Contains("nameof(Foo.CodeBlock.Code), \"var x = 1;\\n\\nvar y = 2;\");").IsTrue(generatedCode);
    }
}
