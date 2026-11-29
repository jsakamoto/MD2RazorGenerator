---
url: /code
title: Code
---

# Code

This page demonstrates how to syntax-highlight code blocks in Razor components coming from markdown files using ["Prismizor"](https://github.com/jsakamoto/Toolbelt.Blazor.Prismizor), a C# port of Prism.js.

The code blocks are rendered by [the custom component](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/SampleSites/BlazorWasmApp1/Components/PrismizorCodeBlock.razor), which is set to the `MD2RazorCodeBlockComponent` MSBuild property in [the project file](https://github.com/jsakamoto/MD2RazorGenerator/blob/main/SampleSites/BlazorWasmApp1/BlazorWasmApp1.csproj).

HTML

```html
<header>
    <!-- This is a comment. -->
    <h1 id="code">Code</h1>
</header>
```

C#

```csharp
using System;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => "Hello World!");
app.Run();
```