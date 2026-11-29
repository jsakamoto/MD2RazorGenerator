# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

MD2RazorGenerator is a NuGet package (`MD2RazorGenerator`, root namespace `Toolbelt.Blazor.MD2Razor`) that turns every `*.md` file in a Blazor project into a Razor component at build time. YAML front matter keys (`url`, `title`, `$using`, `$namespace`, `$attribute`, `$layout`, `$inherit`) and the `MD2RazorDefaultBaseClass` MSBuild property are documented in `README.md`.

## Commands

The SDK is pinned to .NET 11 in `global.json`, which also selects Microsoft.Testing.Platform as the test runner. So `dotnet test` takes `--project`, and runner options go directly on the command line.

```shell
dotnet build MD2RazorGenerator.slnx
dotnet pack MD2RazorGenerator -c Release          # writes the .nupkg to _dist/

# Unit tests (multi-targets net8.0/net9.0/net10.0/net11.0)
dotnet test --project MD2RazorGenerator.Test
dotnet test --project MD2RazorGenerator.Test -f net11.0 --filter "FullyQualifiedName~GeneratedPageTests"

# Build tests (run real `dotnet build` on a fixture project; slow)
dotnet test --project MD2RazorGenerator.Build.Test
```

## Architecture

There are two code generation paths, and both call the same core, `MD2Razor.GenerateCode` in `MD2RazorGenerator.Shared/MD2Razor.cs`. The shared project (`.shproj`) is compiled into both assemblies below.

1. **Roslyn incremental source generator** (`MD2RazorGenerator/MD2RazorGenerator.cs`). It reads `.md` files and `_Imports.razor` files from `AdditionalFiles`, and emits the full component: route, layout and other attributes, plus a `BuildRenderTree` that calls `AddMarkupContent` with the HTML rendered by Markdig. When the `MD2RazorCodeBlockComponent` MSBuild property is set and the document has code blocks, `Internals/CodeBlockComponentWriter.cs` writes `BuildRenderTree` instead. It emits `OpenComponent` for each code block and `OpenElement` for its ancestor elements (lists, quotes, custom containers), and keeps everything else as `AddMarkupContent`. The ancestors cannot be split markup strings, because the browser closes unclosed tags in each markup frame.
2. **MSBuild task** (`MD2RazorGenerator.MSBuild.Task/GenerateRazorClassDeclarationsFromMarkdown.cs`). It runs before `CoreCompile` and writes *declaration-only* partial classes (`declarationOnly: true`) to `obj/.../md2razor/*.g.cs`, then adds them to `Compile`. This exists because the Razor source generator cannot see output from other source generators. Without these declarations, using a Markdown component as `<Greeting />` from a `.razor` file fails (RZ10012). The task skips files whose output is newer than the `.md` file, regenerates everything when the options stored in `.globaloptions` change, and deletes stale `*.g.cs` files.

Packaging details that span several files:

- `MD2RazorGenerator.csproj` runs `dotnet build -c Release` on the MSBuild task project before its own build (target `BuildMD2RazorMSBuildTask`). It copies the task DLLs into `PackageContents/tools/` (gitignored) and packs them under `tools/`. The generator DLL and the Markdig, YamlDotNet and System.Memory DLLs go under `analyzers/dotnet/cs`. Both assemblies must stay on `netstandard2.0`.
- `PackageContents/build/*.targets` ship in the package. `MD2RazorPopulateMarkdownFiles.targets` collects `**\*.md` and `**\_Imports.razor` into `AdditionalFiles`, removes the `.md` files from `Content`, and exposes `ProjectDir`, `RootNamespace`, `MD2RazorDefaultBaseClass` and `MD2RazorCodeBlockComponent` to the generator. `MD2RazorGenerateRazorClassDeclarations.targets` wires up the MSBuild task.
- The generated namespace comes from `RootNamespace` plus the folder path. The class name comes from the file name. Characters that are invalid in identifiers are sanitized by `ValidIdentifier`. The source generator hint name and the task's output file name are the dot-separated relative path, so same-named `.md` files in different folders do not collide.
- `_Imports.razor` `@using` lines are parsed with a regex (`Internals/Imports.cs`). The `@using` lines that apply to a `.md` file come from the `_Imports.razor` files in its folder and its ancestor folders.

## Tests

- `MD2RazorGenerator.Test` references the generator project both as a library (to unit test internal APIs through `InternalsVisibleTo`) and as an analyzer. It imports `MD2RazorPopulateMarkdownFiles.targets` directly, and limits the Markdown inputs with `_MD2Razor_MarkdownFile_Pattern` to `Fixtures\*.md` and `Fixtures\2025+Jan\*.md`. So the `.md` files under `Fixtures/` compile into real components that the tests check with reflection and bUnit. It does **not** run the MSBuild task.
- `MD2RazorGenerator.Build.Test` copies `Fixtures/SampleProjects/Project01` into a temporary work folder under `bin/Debug`, runs `dotnet build` there with XProcess, and inspects the output assembly with Mono.Cecil. Project01 consumes the **NuGet package** by version, not by project reference. The package comes from `_dist/` (the repo `nuget.config`) or from nuget.org. To test local changes, run `dotnet pack` first, and keep in mind that NuGet's global package cache keeps an already restored copy of the same version.

## Versioning and release notes

- The version is in `VersionInfo.props`. When bumping it, also update the `MD2RazorGenerator` package version in `MD2RazorGenerator.Build.Test/Fixtures/SampleProjects/Project01/Project01.csproj` and `SampleSites/BlazorWasmApp1/BlazorWasmApp1.csproj`.
- The pack step reads `RELEASE-NOTES.txt` and extracts the newest `v.X.Y.Z` section into the package release notes with a regex. Keep the existing format: newest first, a `v.X.Y.Z` heading, then `- Fix:` / `- Feature:` lines.

## Sample site

`SampleSites/BlazorWasmApp1` is the live demo on GitHub Pages (`.github/workflows/gh-pages.yml`). It references the published package, not the projects in this repo.
