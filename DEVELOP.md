# Articulate Development

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), plus the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) for the v19 lane; the repository utilities use [.NET file-based apps](https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps).
- [Node.js 24.x](https://nodejs.org/en/download/) and [pnpm 11.19.0](https://pnpm.io/installation).
- [Nerdbank.GitVersioning](https://github.com/dotnet/Nerdbank.GitVersioning) CLI (`dotnet tool install -g nbgv`) for local build and pack commands. Set `ARTICULATE_PACKAGE_VERSION` to use an explicit version instead.
- IDE: Visual Studio 2026, JetBrains Rider, or Visual Studio Code.
- Shell: PowerShell 5+, PowerShell 7+, or Bash (WSL/Linux).

## First Run

1. Clone or fork the repository.
2. Build the solution, client, themes, and sample package.

   ```sh
   dotnet run --file build/build.cs -- build --configuration Debug --client true --sample
   ```

This restores NuGet and Node packages, builds the Back Office client, builds the theme and Markdown editor bundles, builds the .NET solution, and produces NuGet packages.
3. Start the test site.

   ```sh
   dotnet run --file build/build.cs -- site --lane v17
   ```

Use `--lane v18` to test Umbraco 18, or `--lane v19` for the Umbraco 19 prerelease (needs the .NET 11 SDK). Use `--reset` when you need a fresh database; also use it when switching to or from v19, since v19 upgrades the shared database irreversibly. Alternatively, open `src/Articulate.sln`, set `Articulate.Tests.Website` as the startup project, and start it from the IDE.
4. Sign in with the local credentials in `src/Articulate.Tests.Website/appsettings.json`. The test site installs Umbraco and runs the Articulate package migrations automatically.

## Dev Containers

The repository includes a dev container with the required toolchain and supporting CLI tools. Install the [Dev Containers extension for VS Code](https://marketplace.visualstudio.com/items?itemName=ms-vscode-remote.remote-containers).

For an isolated checkout, use **Dev Containers: Clone Repository in Container Volume...** for a branch or the default branch, or **Dev Containers: Clone GitHub Pull Request in Container Volume...** for a pull request.

For a normal local checkout, use **Dev Containers: Reopen in Container**. See the [VS Code isolated container volume guide](https://code.visualstudio.com/docs/devcontainers/containers#_quick-start-open-a-git-repository-or-github-pr-in-an-isolated-container-volume) for details.

## Docker

Docker is optional for local browsing and container deployment checks. CI's fresh-site HTTP E2E option uses native packaged hosts; unit tests and package checks always run. See the [Docker guide](docker/README.md) for ports and credentials, and [`docker/help.md`](docker/help.md) for commands.

```sh
dotnet run --file docker/run.cs -- docker-dev --lane v17
```

Use `--lane` to select another lane. Use `--reset` only when you need a fresh Docker database.

For HTTP E2E tests, use `dotnet run --file build/test.cs -- fresh --lane all` after building the Release packages for each lane with `--sample`. Docker's `docker-test` runs the same suite when you need to check Caddy and the container runtime. See the [E2E guide](src/Articulate.Web/Client/e2e/README.md). Do not run tests against the `art_<lane>` sites.

## Client Development

From `src/Articulate.Web/Client`:

```bash
pnpm install
pnpm run build
```

`pnpm run build`, `pnpm run check` and `pnpm run lint` run every lane in turn. Each lane's Back Office bundle goes to `src/Articulate.Web/obj/<lane>/ClientAssets/`; the theme and Markdown editor assets in `wwwroot` are the same for every lane.

## Compatibility

`ArticulatePackageLane` selects the package lane. `Directory.Build.props` defines `UMBRACO_18_OR_GREATER` for v18 and v19, and `UMBRACO_19_OR_GREATER` for v19. v19 targets `net11.0`; v17 and v18 target `net10.0`. The packages remain separate because the Umbraco extension points are not binary-compatible.

Lane-specific code sits behind `#if UMBRACO_18_OR_GREATER` and `#if UMBRACO_19_OR_GREATER`; search for them to find every API difference. The checked-in API client is generated from v18 OpenAPI.

v19 (Umbraco 19 prerelease) uses the v18 code paths except for search and one migration. Umbraco 19 removes the Examine `ExternalIndex`, so `DefaultArticulateSearcher` queries the published-content index through the Examine search provider, keeping the Articulate 7 and 8 any-word, weighted-field ranking. `IArticulateSearcher` becomes `SearchAsync` without `indexName`. Both searchers rely on `ArticulatePostContentIndexer`, which `ArticulateComposer` registers for every search provider: it adds tags and categories to the searched text and ranks the excerpt above the body, so without it searches miss tag and category matches. Sites that use another search provider register the provider-neutral `UmbracoArticulateSearcher` with `builder.Services.AddUnique<IArticulateSearcher, UmbracoArticulateSearcher>()`, which replaces the default. `MoveArticulateImagePickerToSingleMediaPicker` moves the image picker onto Umbraco 19's single media picker. The net11 SDK packs static web assets as `build/Microsoft.AspNetCore.StaticWebAssets.targets`, which `src/Articulate.Web/build/Articulate.targets` imports.

See [BUILD.md's Client API generation section](BUILD.md#client-api-generation) for generation commands and the v17 schema comparison workflow.

### Back Office client

Feature source lives in `src/Articulate.Web/Client/common/`. The `v17`, `v18` and `v19` folders contain lane metadata and configuration. `src/Articulate.Web/Client/common/src/lane-adapter.ts` maps v17's deprecated `UmbPropertyValueChangeEvent` to `UmbChangeEvent` in later lanes; assert the external `change` behaviour rather than the class name.

`pnpm run check` only type-checks; run `pnpm run build` too, which also checks the decorator transform.

## Build And Pack

See [BUILD.md](BUILD.md) for build parameters, lane boundaries, lock files, API generation, package smoke checks, and CI. Visual Studio client builds stay disabled by default; pass `--client true` when packaging or validating Back Office changes.

## Theme API reference

The wiki covers theme creation and layout. The repository owns the complete theme API contracts and helper implementations:

- [`IMasterModel.cs`](src/Articulate/Models/IMasterModel.cs)
- [`MasterModel.cs`](src/Articulate/Models/MasterModel.cs)
- [`PublishedContentExtensions.cs`](src/Articulate/Models/PublishedContentExtensions.cs)

## Schema And Data

If you change the underlying Umbraco schema, installed content, or media, recreate the Articulate package in the back office with its dependencies, then resave `package.zip` and commit it.
