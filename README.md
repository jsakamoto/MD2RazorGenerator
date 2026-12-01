# "MD2RazorGenerator" - Markdown to Razor Component Generator for Blazor

[![NuGet Package](https://img.shields.io/nuget/v/MD2RazorGenerator.svg)](https://www.nuget.org/packages/MD2RazorGenerator/) [![unit tests](https://github.com/jsakamoto/MD2RazorGenerator/actions/workflows/unit-tests.yml/badge.svg)](https://github.com/jsakamoto/MD2RazorGenerator/actions/workflows/unit-tests.yml) [![Discord](https://img.shields.io/discord/798312431893348414?style=flat&logo=discord&logoColor=white&label=Blazor%20Community&labelColor=5865f2&color=gray)](https://discord.com/channels/798312431893348414/1202165955900473375)

## Summary

MD2RazorGenerator is a C# source generator NuGet package for Blazor. It converts Markdown files (`.md`) into Razor components. Once you install this package, every Markdown file in your Blazor project is compiled into a Razor component automatically.

![](https://raw.githubusercontent.com/jsakamoto/MD2RazorGenerator/refs/heads/main/.assets/social-media.png)

You can see it in action on the live demo site, [https://jsakamoto.github.io/MD2RazorGenerator/](https://jsakamoto.github.io/MD2RazorGenerator/).

The generated components work with all Blazor render modes, including Server, WebAssembly, and static Server-Side Rendering (SSR). Hot reload is also supported, whichever hosting model you choose.

MD2RazorGenerator supports .NET 8 or later.

For a quick visual overview, watch the introduction video by Jimmy Engström.

[![](https://raw.githubusercontent.com/jsakamoto/MD2RazorGenerator/refs/heads/main/.assets/youtube-video-thumbnail.png)](https://youtu.be/3ABOgEScyRc)

## Quick Start

**1.** Install the NuGet package with the .NET CLI. You can also use the NuGet Package Manager in Visual Studio.

```shell
dotnet add package MD2RazorGenerator
```

**2.** Add a Markdown file to your project. For example, create a file named `Greeting.md` in the `Pages` folder.

```markdown
# Hello, World!
```

**3.** The `Greeting` Razor component is generated automatically. You can use it anywhere in your Blazor application.

```razor
@* Pages/Index.razor *@
@page "/"

<Greeting />
```

## Creating Routable Page Components

To make a generated component routable, set `url` in the YAML front matter at the top of your Markdown file. It works in the same way as the `@page` directive in `.razor` files. For example, write the following in `Home.md`.

```markdown
---
url: /home
---
# Hello, World!
```

This generates the `Home` Razor component, and you can navigate to `/home` in your Blazor application. You can also set multiple URLs with the YAML sequence syntax.

```markdown
---
url: [/, /home]
---
```

## Available YAML Front Matter Keys

You can use the following keys in the YAML front matter of Markdown files.

| Key        | Description | Sequence Supported |
|------------|-------------|--------------------|
| url        | The URL(s) of the component. Works like the `@page` directive. | Yes |
| title      | The page title. When it is set, the generated component includes a `<PageTitle>` component. | No |
| $using     | The using directives for the generated component. Works like the `@using` directive. | Yes |
| $namespace | The namespace of the generated component. | No |
| $attribute | The attributes of the generated component. Works like the `@attribute` directive. | Yes |
| $layout    | The layout class of the generated component. Works like the `@layout` directive. | No |
| $inherit   | The base class of the generated component. Works like the `@inherits` directive. | No |

## MSBuild Properties

You can control the behavior of MD2RazorGenerator with the following MSBuild properties. Set them in your project file.

| Property | Description | Default Value |
|----------|-------------|---------------|
| MD2RazorDefaultBaseClass | The default base class of the generated components. | `Microsoft.AspNetCore.Components.ComponentBase` |
| MD2RazorCodeBlockComponent | The Razor component that renders code blocks. See [Rendering Code Blocks with Your Own Component](#rendering-code-blocks-with-your-own-component). | (none) |

## Rendering Code Blocks with Your Own Component

By default, a code block is rendered as a `<pre><code class="language-xxx">` element, in the same way as Markdig renders it.

You can render code blocks with your own Razor component instead. To do this, set the type name of the component to the `MD2RazorCodeBlockComponent` MSBuild property in your project file.

```xml
<PropertyGroup>
  <MD2RazorCodeBlockComponent>YourNamespace.Components.CodeBlock</MD2RazorCodeBlockComponent>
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

Here is a simple example. For a component that highlights the syntax, see [Appendix: Code Syntax Highlighting](#appendix-code-syntax-highlighting).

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

MD2RazorGenerator reads the `@using` directives in `_Imports.razor` files and applies them to the generated components. However, the parser uses a simple approach based on regular expressions, so it may not handle complex cases correctly. For example,

- A comment on the same line as a `@using` directive may break the parsing.
- A directive that spans multiple lines may not be recognized.

For the best results, keep the `@using` directives in `_Imports.razor` files simple, with one directive on each line.

## Appendix: Code Syntax Highlighting

MD2RazorGenerator doesn't highlight the syntax of code blocks by itself. This section shows two ways to do it, with [Prismizor](https://github.com/jsakamoto/Toolbelt.Blazor.Prismizor) or with [Prism.js](https://prismjs.com/).

- **Prismizor** highlights code blocks in C# while the component renders, without JavaScript. It also works in static SSR. It requires .NET 10 or later.
- **Prism.js** highlights code blocks with JavaScript in the browser, after the component has rendered. The steps below don't work in static SSR, because they call Prism.js from `OnAfterRenderAsync`, and static SSR doesn't call it.

### Using Prismizor

Prismizor is a C# port of Prism.js. Follow these steps to render code blocks with it.

**1.** Add the Prismizor NuGet package to your project.

```shell
dotnet add package Toolbelt.Blazor.Prismizor
```

**2.** Add a link to a theme CSS file of Prismizor. Put it in your fallback page, such as `wwwroot/index.html`, or in `App.razor`.

```html
<link rel="stylesheet" href="_content/Toolbelt.Blazor.Prismizor/themes/prism.min.css" />
```

**3.** Register the languages that your code blocks use in `Program.cs`. The first argument of `Register()` is the language. The rest are the aliases that the code blocks can use, such as `html` in `` ```html ``. You can always use the Prism.js language ID, such as `csharp`, without giving it as an alias.

```csharp
// Program.cs
using Toolbelt.Blazor.Extensions.DependencyInjection;
using Toolbelt.Blazor.Prismizor;
...
builder.Services.AddPrismizorLanguageRegistry(registry =>
{
    registry.Register(PrismizorLanguages.Markup, "html");
    registry.Register(PrismizorLanguages.CSharp);
});
```

Only the languages registered here are referenced from your code, so the trimming can remove the grammars of the other languages. If your app uses prerendering or the Interactive Auto render mode, register the languages in both projects, the server project and the client project.

**4.** Add a component that highlights a code block with Prismizor. For example, create `Components/PrismizorCodeBlock.razor`.

```razor
@using Toolbelt.Blazor.Prismizor
@inject IPrismizorLanguageRegistry LanguageRegistry
<pre class="language-@_grammar.Id" @attributes="AdditionalAttributes"><code class="language-@_grammar.Id">@_highlightedCode</code></pre>

@code {
    [Parameter, EditorRequired] public string Code { get; set; } = "";

    [Parameter, EditorRequired] public string Language { get; set; } = "";

    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private Grammar _grammar = PrismizorLanguages.Plain;

    private MarkupString _highlightedCode;

    protected override void OnParametersSet()
    {
        _grammar = LanguageRegistry.TryGet(Language, out var grammar) ? grammar : PrismizorLanguages.Plain;
        _highlightedCode = new MarkupString(PrismizorHighlighter.Highlight(Code, _grammar, LanguageRegistry));
    }
}
```

You can't use the `CodeBlock` component of Prismizor here directly, because its `Language` parameter takes a grammar object, not a language name. The component above finds the grammar from the language name with the language registry that you set up in step 3. A code block of a language that is not registered stays plain text.

**5.** Set the component to the `MD2RazorCodeBlockComponent` MSBuild property in your project file.

```xml
<PropertyGroup>
  <MD2RazorCodeBlockComponent>YourNamespace.Components.PrismizorCodeBlock</MD2RazorCodeBlockComponent>
</PropertyGroup>
```

The [demo site](https://jsakamoto.github.io/MD2RazorGenerator/code) uses these steps. See [its source code](https://github.com/jsakamoto/MD2RazorGenerator/tree/main/SampleSites/BlazorWasmApp1) as well.

### Using Prism.js

Follow these steps to highlight code blocks with Prism.js.

**1.** Add the Prism.js CSS and JavaScript files to your project. One of the easiest ways is to use a CDN. Add the following to your fallback page, such as `wwwroot/index.html`.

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

**2.** Add a code-behind file for your Markdown file. For example, create `Greeting.md.cs` in the same folder as `Greeting.md`.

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

You don't have to write a code-behind file for each Markdown file. Instead, you can write the highlighting code in a base class, and set the base class with the `$inherit` key in the YAML front matter. To apply the base class to all Markdown files at once, set it to the `MD2RazorDefaultBaseClass` MSBuild property.

## Appendix: Comparison with Other Markdown Libraries for Blazor

There are several libraries that render Markdown as HTML in Blazor applications, such as [Radzen Blazor Markdown](https://blazor.radzen.com/markdown#text), [Blazorise Markdown](https://blazorise.com/docs/extensions/markdown), and [MudBlazor.Markdown](https://github.com/MyNihongo/MudBlazor.Markdown). These libraries usually load Markdown text, convert it to HTML, and render it at run time.

MD2RazorGenerator has the following advantages over them.

- **Native Markdown editing.** You work with plain Markdown (`.md`) files, so you can use Markdown editors and their features, such as live preview, syntax highlighting, and linting.
- **Build-time conversion.** MD2RazorGenerator converts Markdown files into Razor components at build time, with a C# source generator. No conversion from Markdown to HTML happens while your application runs.
- **No run-time overhead.** Because the conversion happens at build time, parsing and rendering Markdown costs no extra memory or processing at run time. Pages load faster and use less memory.
- **No increase in app size.** Run-time Markdown libraries often need to bundle a parser library, which makes the published Blazor application bigger. MD2RazorGenerator adds no such dependency, so your app stays small.
- **Routable page components.** Each Markdown file becomes a routable Razor component. You can define pages directly in Markdown with simple YAML front matter.
- **Seamless integration.** The generated components behave like standard Razor components. You can use them anywhere in your Blazor application, with no special wrappers or controls.

## Release Notes

See [Release Notes](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/RELEASE-NOTES.txt).

## License & Third Party Notices

- [Mozilla Public License Version 2.0](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/LICENSE)
- [Third party notices](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/THIRDPARTYNOTICES.txt)
