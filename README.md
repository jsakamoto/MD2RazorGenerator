# "MD2RazorGenerator" - Markdown to Razor Component Generator for Blazor

[![NuGet Package](https://img.shields.io/nuget/v/MD2RazorGenerator.svg)](https://www.nuget.org/packages/MD2RazorGenerator/) [![unit tests](https://github.com/jsakamoto/MD2RazorGenerator/actions/workflows/unit-tests.yml/badge.svg)](https://github.com/jsakamoto/MD2RazorGenerator/actions/workflows/unit-tests.yml) [![Discord](https://img.shields.io/discord/798312431893348414?style=flat&logo=discord&logoColor=white&label=Blazor%20Community&labelColor=5865f2&color=gray)](https://discord.com/channels/798312431893348414/1202165955900473375)

## Summary

MD2RazorGenerator is a C# source generator NuGet package for Blazor that converts Markdown files (`.md`) into Razor components. Once you install this NuGet package, any Markdown files (`.md`) in your Blazor project will automatically be compiled into Razor components.

![](https://raw.githubusercontent.com/jsakamoto/MD2RazorGenerator/refs/heads/main/.assets/social-media.png)

Live Demo Site: [https://jsakamoto.github.io/MD2RazorGenerator/](https://jsakamoto.github.io/MD2RazorGenerator/)

Generated components work seamlessly with all Blazor rendering modes, including Server, WebAssembly, and Server-Side Rendering (SSR). It also fully supports hot reload, ensuring a smooth and productive development experience regardless of your chosen hosting model.

For a quick visual overview, watch Jimmy Engström’s introduction video:

[![](https://raw.githubusercontent.com/jsakamoto/MD2RazorGenerator/refs/heads/main/.assets/youtube-video-thumbnail.png)](https://youtu.be/3ABOgEScyRc)

## Quick Start

**1.** Install the NuGet package via the .NET CLI:

```shell
dotnet add package MD2RazorGenerator
```

Or use the NuGet Package Manager in Visual Studio.

**2.** Add a Markdown file to your project. For example, create a file named `Greeting.md` in the `Pages` folder:

```markdown
# Hello, World!
```

**3.** The `Greeting` Razor component will be generated automatically. You can use it anywhere in your Blazor application:

```html
<!-- Pages/Index.razor -->
@page "/"

<Greeting />
```

## Creating Routable Page Components

To make a generated component routable, specify a `url` in the YAML front matter at the top of your Markdown file. This works the same as the `@page` directive in `.razor` files. For example, the following in `Home.md`:

```markdown
---
url: /home
---
# Hello, World!
```

This will generate a `Home` Razor component, allowing you to navigate to `/home` in your Blazor application. You can also specify multiple URLs using YAML sequence syntax:

```markdown
---
url: [/, /home]
---
```

## Available YAML Front Matter Keys

The following keys are available in the YAML front matter of Markdown files:

| Key        | Description | Sequence Supported |
|------------|-------------|--------------------|
| url        | The URL(s) for the component. Functions like the `@page` directive. | Yes |
| title      | The page title. If specified, a `<PageTitle>` component will be included in the generated Razor component. | No |
| $using     | Using directives for the generated Razor component. Functions like the `@using` directive. | Yes |
| $namespace | The namespace for the generated Razor component. | No |
| $attribute | Attributes for the generated Razor component. Functions like the `@attribute` directive. | Yes |
| $layout    | The layout class for the generated Razor component. Functions like the `@layout` directive. | No |
| $inherit   | The base class for the generated Razor component. Functions like the `@inherits` directive. | No |

## MSBuild Properties

You can control the behavior of MD2RazorGenerator with the following MSBuild properties:

| Property | Description | Default Value |
|----------|-------------|---------------|
| MD2RazorDefaultBaseClass | The default base class for generated Razor components. | `Microsoft.AspNetCore.Components.ComponentBase` |
| MD2RazorCodeBlockComponent | The Razor component that renders code blocks. See [Rendering Code Blocks with Your Own Component](#rendering-code-blocks-with-your-own-component). | (none) |

## Rendering Code Blocks with Your Own Component

By default, a code block is rendered as a `<pre><code class="language-xxx">` element, in the same way as Markdig renders it.

You can render code blocks with your own Razor component instead, for example to add syntax highlighting. Set the type name of the component to the `MD2RazorCodeBlockComponent` MSBuild property in your project file.

```xml
<PropertyGroup>
  <MD2RazorCodeBlockComponent>MyApp.Components.CodeBlock</MD2RazorCodeBlockComponent>
</PropertyGroup>
```

The component renders the whole code block, including the `<pre>` and `<code>` elements. It receives the following parameters.

| Parameter | Type | Description |
|-----------|------|-------------|
| Code | `string` | The text in the code block. Line breaks are LF, and there is no line break at the end. |
| Language | `string` | The language name after the opening fence, such as `csharp`. It is an empty string when there is no language name. Indented code blocks also get an empty string. |
| Arguments | `string` | The rest of the opening fence line after the language name, as it is. For example, ```` ```csharp title="Program.cs" {1,3} ```` passes `title="Program.cs" {1,3}`. It is passed only when it is not empty. |
| AdditionalAttributes | `IReadOnlyDictionary<string, object>` | The attributes in braces on the opening fence line. For example, ```` ```csharp {.my-class #my-id data-x=1} ```` passes `id`, `class`, and `data-x`. The `language-xxx` class that Markdig adds is not included. It is passed only when there are attributes. |

The component must have the `Code` and `Language` parameters. It doesn't need the `Arguments` and `AdditionalAttributes` parameters if your Markdown files don't use them. If a Markdown file uses them and the component doesn't have them, the build fails.

Here is a simple example.

```razor
@* Components/CodeBlock.razor *@
<pre @attributes="AdditionalAttributes"><code class="language-@Language">@Code</code></pre>

@code {
    [Parameter] public string Code { get; set; } = "";

    [Parameter] public string Language { get; set; } = "";

    [Parameter] public string? Arguments { get; set; }

    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
}
```

Please note the following points.

- Diagram code blocks, such as ```` ```mermaid ````, are not passed to the component. They are rendered in the same way as Markdig renders them.
- A code block is passed to the component when it is at the top level, or inside lists, block quotes, and custom containers (`:::`). A code block inside any other element, such as a footnote, is rendered in the same way as Markdig renders it.
- Markdig reads only the first `{` on the opening fence line as the start of attributes.
  - If the braces don't follow the attribute syntax, such as `{1,3-5}`, the whole text stays in `Arguments`, and no attributes are set.
  - Text after valid attribute braces is dropped. For example, in ```` ```csharp {.foo} title="Program.cs" ````, `title="Program.cs"` is lost. Write the attribute braces at the end of the line.
- Markdig reads ```` ```csharp:Program.cs ```` (no space) as the language name `csharp:Program.cs`.

## Known Limitations

### Code Blocks Inside Raw HTML

When you set the `MD2RazorCodeBlockComponent` MSBuild property, a code block between raw HTML tags, such as `<details>` and `</details>`, may not be rendered correctly. The HTML before and after the code block becomes separate pieces of markup, so the browser may close the `<details>` element before the code block. Please avoid putting code blocks between raw HTML tags.

### _Imports.razor Parsing

MD2RazorGenerator now supports reading `@using` directives from `_Imports.razor` files to apply them to generated components. However, the parser uses a simple regex-based approach that may not correctly handle complex scenarios. In particular:

- Comments within the same line as a `@using` directive might cause parsing issues
- Multi-line directives might not be properly recognized

For best results, keep your `@using` directives in `_Imports.razor` files simple and on dedicated lines.

## Appendix: Code Syntax Highlighting

This NuGet package does not provide code syntax highlighting itself. To enable code syntax highlighting, you can use [Prismizor](https://github.com/jsakamoto/Toolbelt.Blazor.Prismizor) or [Prism.js](https://prismjs.com/).

### Using Prismizor

Prismizor is a C# port of Prism.js. It highlights code blocks while the component renders, without JavaScript. Prismizor requires .NET 10 or later. Follow these steps:

**1.** Add the Prismizor NuGet package to your project:

```shell
dotnet add package Toolbelt.Blazor.Prismizor
```

**2.** Add a link to a theme CSS file of Prismizor to your fallback page, such as `wwwroot/index.html`, or to `App.razor`:

```html
<link rel="stylesheet" href="_content/Toolbelt.Blazor.Prismizor/themes/prism.min.css" />
```

**3.** Add a component that highlights a code block with Prismizor. For example, create `Components/PrismizorCodeBlock.razor`:

```razor
@using Toolbelt.Blazor.Prismizor
<pre class="language-@_grammar.Id" @attributes="AdditionalAttributes"><code class="language-@_grammar.Id">@_highlightedCode</code></pre>

@code {
    [Parameter, EditorRequired] public string Code { get; set; } = "";

    [Parameter, EditorRequired] public string Language { get; set; } = "";

    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private Grammar _grammar = PrismizorLanguages.Plain;

    private MarkupString _highlightedCode;

    protected override void OnParametersSet()
    {
        _grammar = GetGrammar(Language);
        _highlightedCode = new MarkupString(PrismizorHighlighter.Highlight(Code, _grammar));
    }

    private static Grammar GetGrammar(string language)
    {
        switch (language)
        {
            case "html": return PrismizorLanguages.Markup;
            case "csharp": return PrismizorLanguages.CSharp;
            default: return PrismizorLanguages.Plain;
        }
    }
}
```

The `CodeBlock` component of Prismizor can't be used here directly, because its `Language` parameter is a grammar object, not a language name. The component above finds the grammar from the language name. Add a case to the `switch` statement for each language that you use. Please don't use a dictionary for this. A `switch` statement lets the trimming remove the grammars of the languages that you don't use.

**4.** Set the component to the `MD2RazorCodeBlockComponent` MSBuild property in your project file:

```xml
<PropertyGroup>
  <MD2RazorCodeBlockComponent>YourNamespace.Components.PrismizorCodeBlock</MD2RazorCodeBlockComponent>
</PropertyGroup>
```

### Using Prism.js

Prism.js highlights code blocks with JavaScript in the browser, after the component has rendered. Follow these steps:

**1.** Add the Prism.js CSS and JS files to your project. One of the easiest ways is to use a CDN. Add the following to your fallback page, such as `wwwroot/index.html`:

```html
<!DOCTYPE html>
<html lang="en">
<head>
    ...

    <!-- Add this line to include Prism.js CSS file. -->
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/prism/1.30.0/themes/prism.min.css" integrity="sha512-tN7Ec6zAFaVSG3TpNAKtk4DOHNpSwKHxxrsiw4GHKESGPs5njn/0sMCUMl2svV4wo4BK/rCP7juYz+zx+l6oeQ==" crossorigin="anonymous" referrerpolicy="no-referrer" />

    ...
</head>

<body>

    ...

    <!-- Add these two lines to load Prism.js JavaScript files. -->
    <script src="https://cdnjs.cloudflare.com/ajax/libs/prism/1.30.0/components/prism-core.min.js" integrity="sha512-Uw06iFFf9hwoN77+kPl/1DZL66tKsvZg6EWm7n6QxInyptVuycfrO52hATXDRozk7KWeXnrSueiglILct8IkkA==" crossorigin="anonymous" referrerpolicy="no-referrer"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/prism/1.30.0/plugins/autoloader/prism-autoloader.min.js" integrity="sha512-SkmBfuA2hqjzEVpmnMt/LINrjop3GKWqsuLSSB3e7iBmYK7JuWw4ldmmxwD9mdm2IRTTi0OxSAfEGvgEi0i2Kw==" crossorigin="anonymous" referrerpolicy="no-referrer"></script>

</body>
</html>
```

**2.** Add a code-behind file for your Markdown file. For example, create `Greeting.md.cs` in the same folder as `Greeting.md`:

```csharp
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
namespace YourNamespace.Pages;

public partial class Greeting
{
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Call Prism to highlight code blocks after rendering
        await JsRuntime.InvokeVoidAsync("Prism.highlightAll");
    }
}
```

Alternatively, you can create a base class that handles code syntax highlighting and specify this base class in your Markdown file using the `$inherit` key in the YAML front matter. This allows you to centralize the highlighting logic and reuse it across multiple generated components.  
Instead of specifying the base class in each Markdown file, you can also set the base class for all Markdown files at once by configuring the `MD2RazorDefaultBaseClass` MSBuild property. This makes it easy to apply the same base class to every generated component in your project.

## Appendix: Comparison with Other Markdown Libraries for Blazor

Several libraries are available for rendering Markdown as HTML in Blazor applications, such as [Radzen Blazor Markdown](https://blazor.radzen.com/markdown#text), [Blazorise Markdown](https://blazorise.com/docs/extensions/markdown), and [MudBlazor.Markdown](https://github.com/MyNihongo/MudBlazor.Markdown). These libraries typically load Markdown text, convert it to HTML, and render it at runtime.

**Key advantages of MD2RazorGenerator:**

- **Native Markdown Editing:** Since you work directly with plain Markdown (`.md`) files, you can take full advantage of Markdown-compatible editors and their rich ecosystem of Markdown-specific features, such as live preview, syntax highlighting, and linting.
- **Build-Time Conversion:** Unlike runtime libraries, MD2RazorGenerator uses a C# source generator to convert Markdown files into Razor components at build time. No Markdown-to-HTML conversion occurs during application execution.
- **No Runtime Overhead:** Since conversion happens at build time, there is no additional memory usage or processing cost at runtime for Markdown parsing or rendering. This results in faster page loads and lower memory consumption.
- **No Increase in App Size:** Runtime Markdown libraries often require bundling additional parsing libraries, which can increase the size of the published Blazor application. MD2RazorGenerator does not add such dependencies, keeping your app lightweight.
- **Routable Page Components:** Each Markdown file becomes a fully routable Razor component, allowing you to define pages directly from Markdown with simple YAML front matter configuration.
- **Seamless Integration:** The generated components behave like standard Razor components, making it easy to use them throughout your Blazor application without special wrappers or controls.

In summary, MD2RazorGenerator provides an efficient and seamless way to use Markdown in Blazor, with significant benefits in performance, simplicity, and application size compared to traditional runtime Markdown libraries.

## Release Notes

See [Release Notes](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/RELEASE-NOTES.txt).

## License & Third Party Notices

- [Mozilla Public License Version 2.0](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/LICENSE)
- [Third party notices](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/THIRDPARTYNOTICES.txt)
