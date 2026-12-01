---
applyTo: "src/**/*.cs,src/**/*.cshtml,src/**/*.csproj,Directory.Build.props,Directory.Packages.props"
---

# C# and MSBuild

- Both lanes compile the same source. Where Umbraco 17 and 18 APIs differ, branch with `#if UMBRACO_18_OR_GREATER` (defined in `Directory.Build.props` for v18). DEVELOP.md "Compatibility" lists the known differences and the files that hold them - follow those patterns and add a row when you introduce a new one.
- Lane-only files are excluded in the project file rather than wrapped in `#if`, e.g. `src/Articulate/Swagger/V17/` and `Swagger/V18/`. Keep that split when adding lane-specific OpenAPI code.
- One top-level type per file (StyleCop SA1402, see `stylecop.json`). Name the file after the type.
- Nullable warnings are errors. Don't add `!` or `#nullable disable` to silence them without a clear reason.
- `GenerateDocumentationFile` is on; add XML docs to new public APIs in the packable projects.
- Follow the surrounding file's namespace and `using` style. `UseArticulateUsings` adds shared global usings to projects that opt in.
- Package versions are central in `Directory.Packages.props`, with per-lane floors for Umbraco, TinyMCE.Umbraco and Markdig. Changing them means regenerating lock files for both lanes (BUILD.md "NuGet lock files") and updating BUILD.md's floor tables. For Umbraco floor bumps, use the `umbraco-update` skill.
- Theme Razor views under `App_Plugins/Articulate/Themes/` compile into `Articulate.Web.dll`. The theme API contracts are `src/Articulate/Models/IMasterModel.cs`, `MasterModel.cs` and `PublishedContentExtensions.cs` - treat changes there as breaking for custom themes.
- Changing the installed schema or starter content means recreating `package.zip` in the back office (DEVELOP.md "Schema And Data").
