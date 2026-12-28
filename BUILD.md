# Articulate Build

This is the canonical reference for the build system and CI pipeline. For day-to-day developer setup, see [DEVELOP.md](DEVELOP.md).

`build/build.cs` is the repo-owned entry point for local and CI build, client, and test-site tasks:

```text
dotnet run --file build/build.cs -- help
dotnet run --file build/build.cs -- help <command>
```

The CLI implementation is authoritative for command behaviour. [`build/help.md`](build/help.md) is the canonical user-facing command and option reference, including defaults and environment requirements.

## Build workflow notes

For current command syntax, options, and defaults, use [`build/help.md`](build/help.md) or `dotnet run --file build/build.cs -- help <command>`.

The packable package is produced by `src/Articulate.Web/Articulate.Web.csproj` (`PackageId=Articulate`). Packages are written under `build/$(Configuration)/v17` or `build/$(Configuration)/v18`.

Set `ARTICULATE_PACKAGE_VERSION` to override the calculated package version. The sample package supports the native and Docker test sites. It is included in the one-day `lane-packages-<lane>` CI hand-off artefacts, but not the final `Articulate-<version>` artefacts.

Each lane has its own `bin/<lane>/` and `obj/<lane>/`, so lanes build back to back without `--clean`. Build one lane at a time. CI builds each lane in its own job.

`--clean` deletes every `bin`/`obj` folder under `src/`; the Docker runner's `--clean` passes it through. It leaves the local test site unchanged; use `site --reset` for that.

## CI trigger policy

The workflow runs on pull requests targeting any branch when they are opened, updated, reopened or labelled. Push builds run on `develop`, `main`, `release/**` and `v*` tags. Use **Run workflow** for a feature branch without a PR. Superseded PR and `develop` runs are cancelled. Push runs on release branches and tags are not cancelled by later runs.

### Docs site workflow

`.github/workflows/docs.yml` is a separate workflow that builds and publishes the Starlight docs in `docs/`. See [DEVELOP.md](DEVELOP.md#documentation-site) for working on the docs locally.

- Pull requests that touch `docs/**` or the workflow itself get a build only. Pushes to `develop` that touch the same paths build and deploy. **Run workflow** republishes `develop` on demand.
- The build job (Node 24, pnpm from `docs/package.json`) runs `pnpm run build`, which type-checks, builds the site and fails on broken internal links.
- The deploy job runs only for `develop` in `Shazwazza/Articulate`. It uses the `github-pages` environment with `pages: write` and `id-token: write`, and publishes to https://shazwazza.github.io/Articulate/. The repository needs **Settings > Pages > Source: GitHub Actions**.
- To move the site to a custom domain, set `DOCS_SITE` and `DOCS_BASE` in the workflow's build step (see `docs/astro.config.mjs`) and add the domain in the Pages settings.
- `build.yml` still runs on docs-only pull requests, because it has no path filter.

### CI jobs and E2E

Both lanes build, run unit tests and inspect packages. Each build job uploads its packages as a one-day `lane-packages-<lane>` artefact.

Fresh-site HTTP E2E is off by default for routine CI. Enable it for both lanes with the **Run fresh-site HTTP E2E** manual input, the `e2e` PR label or the repository variable `E2E=true`. Runs on `release/**` branches, PRs targeting those branches and `v*` tags always run E2E.

A separate publish job uploads the final `Articulate-<version>` artefacts after both builds pass and E2E passes or was not selected. A build or E2E failure in either lane blocks final uploads for both. Cancelled workflows do not publish.

Every push build (merges to `develop`, `main` or `release/**`, and `v*` tags) offers a push to the [MyGet feed](https://www.myget.org/F/shazwazza/api/v3/index.json). After the publish job succeeds, the `myget` job waits for approval in the protected `myget` environment; approve it from the run's **Review deployments** prompt or leave it to expire. For other branches, select **Push Articulate packages to the MyGet feed** in **Run workflow**; that also needs approval. The job pushes both lanes' `Articulate` packages and symbols from the final `Articulate-<version>` artefacts. The sample theme is not pushed. Existing versions are skipped. A newer `develop` merge cancels an older run that is still waiting for approval. This requires the `MYGET_API_KEY` secret.

Builds of `main`, `release/**` and `v*` tags also offer a push to [nuget.org](https://www.nuget.org/packages/Articulate). The `nuget` job waits for approval in the protected `nuget` environment, which only accepts deployments from those refs. It pushes the same packages and symbols, and refuses any version with a commit-hash suffix (`.g<sha>` or `-g<sha>`), so only refs matching `publicReleaseRefSpec` in `version.json` can publish. It authenticates with [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing), so there is no API key secret. The nuget.org account `shandem` needs a Trusted Publishing policy for repository `Shazwazza/Articulate`, workflow file `build.yml` and environment `nuget`.
The testing audit exception disables final uploads. Local `act` runs skip E2E and all uploads.

When the native E2E step fails, CI retains host logs for one day. Certificates, databases and Playwright traces are not uploaded.

## Common build commands

Local debug build with the Back Office client:

```sh
dotnet run --file build/build.cs -- build --configuration Debug --client true
```

v17 release package with sample theme:

```sh
dotnet run --file build/build.cs -- build --lane v17 --sample
```

v18 release package with sample theme:

```sh
dotnet run --file build/build.cs -- build --lane v18 --sample
```

CI / release build for both lanes:

```sh
# Run once per lane.
dotnet run --file build/build.cs -- build --lane v17 --clean --client true --tests --sample
dotnet run --file build/build.cs -- build --lane v18 --clean --client true --tests --sample
```

### Run CI locally with act

Run the GitHub Actions build job locally with `act`:

```sh
act -W ./.github/workflows/build.yml -j build
```

Repository defaults in `.actrc` provide the runner image, parallel lane jobs, cleanup, and `ACT=true`. `-j build` selects this workflow job; omit it only when intentionally running every workflow job.

## Package lanes

| Lane  | Package line     | Umbraco support | Target framework | Output folder       |
|-------|------------------|-----------------|------------------|---------------------|
| `v17` | Articulate 7.x | Umbraco 17.8.3 through 17.x | `net10.0` | `build/Release/v17` |
| `v18` | Articulate 8.x | Umbraco 18.3.3 through 18.x | `net10.0` | `build/Release/v18` |

The lanes produce separate NuGet packages because their Umbraco extension points are not binary-compatible.

## Updating branches

Both lanes are built from `develop`, and pull requests target it. There are no long-lived per-lane branches at the moment. Releases are tagged from `develop`; see the [release skill](.github/skills/cut-release/SKILL.md) for the steps.

If an independent LTS or STS patch branch is needed, apply version and lock-file changes separately for each lane. `build/promote.cs` cherry-picks compatible commits into an isolated candidate and validates it. It does not adapt lane-specific versions or update the target branch. See [promotion utility](build/promote-help.md).

`version.json` defines the Articulate 7.x version through NBGV. `version-v18.txt` defines the Articulate 8.x base version. The build runner appends NBGV commit metadata when present: a v18 base of `8.0.0` produces `8.0.0.gabcdef`. Change the text file to advance the v18 release; callers normally use these version sources. `develop` carries `-alpha` versions; release commits set the final versions.

Vite writes each lane's Back Office bundle and `umbraco-package.json` to `src/Articulate.Web/obj/<lane>/ClientAssets/`, served under `/App_Plugins/Articulate/`. The client rebuilds when its inputs, build mode or package version change.

### Client API generation

Client source, tooling, and the generated Articulate API client are shared under `src/Articulate.Web/Client/common/`. The lane folders retain only package metadata and small compatibility adapters; the Markdown property editor uses Umbraco's native Markdown input.

The checked-in client is generated from the v18 OpenAPI document because its request-body types are stricter and its response types are safely broad for both lanes. The package scripts fetch both documents from the local `Articulate.Tests.Website` on `https://localhost:44366`. Start each lane in turn:

```sh
dotnet run --file build/build.cs -- site --lane v17 --reset
pnpm --dir src/Articulate.Web/Client/v17 run generate:api
# stop the test website
dotnet run --file build/build.cs -- site --lane v18 --reset
pnpm --dir src/Articulate.Web/Client/v18 run generate:api
# stop the test website
```

v18 updates `common/src/api/`; v17 writes a temporary comparison client to `common/.api-check/v17/`. Compare that output with the checked-in client manually. Keep one common client. If the route or wire format differs, fix the API metadata before adding lane-specific UI code.

## NuGet lock files

The two shipped packages use lock files (opt-in via `RestorePackagesWithLockFile=true`):

- `src/Articulate.Web/packages.v17.lock.json`, `…packages.v18.lock.json`
- `src/Articulate.Theme.Sample/packages.v17.lock.json`, `…packages.v18.lock.json`

CI and the build script use `--locked-mode`, so these files must be checked in and kept current.

### After any dependency change

When you change a package reference, project reference, or centralized version in `Directory.Packages.props`, regenerate the lock files for both lanes. Run this from the repository root before a local build:

```sh
dotnet run --file build/build.cs -- build --lane v17 --update-locks --clean
```

`--update-locks` always refreshes both lanes and is rejected by CI and `act`. For a restore without a build, run the two lane-specific commands directly:

```sh
dotnet restore ./src/Articulate.sln -p:ArticulatePackageLane=v17 -p:RestoreLockedMode=false --force-evaluate
dotnet restore ./src/Articulate.sln -p:ArticulatePackageLane=v18 -p:RestoreLockedMode=false --force-evaluate
```

`--force-evaluate` re-evaluates NuGet sources and props without rebuilding the MSBuild graph, so a CPM-only change still triggers a fresh dependency resolve. `-p:RestoreLockedMode=false` is required when the in-tree lock files pin an older dependency floor. CI restores use locked mode.

Current floors in `Directory.Packages.props`:

| Lane | Package | Floor |
|------|---------|-------|
| `v17` | `Umbraco.Cms.*` | `[17.8.3,18.0.0)` |
| `v18` | `Umbraco.Cms.*` | `[18.3.3,19.0.0)` |
| `v17` | `TinyMCE.Umbraco` | `[17.5.0,18.0.0)` |
| `v18` | `TinyMCE.Umbraco` | `[18.0.0,19.0.0)` |

### Back Office client floors

The Back Office client package must target the same Umbraco major lane.

| Lane | Client package floor |
|------|----------------------|
| `v17` | `@umbraco-cms/backoffice ^17.8.3` |
| `v18` | `@umbraco-cms/backoffice ^18.3.3` |

The client package is a development dependency. It is not included in the Articulate NuGet package. Umbraco supplies the Back Office runtime.

To update a client floor:

1. Change the matching lane `package.json`.
2. Run `pnpm install` from `src/Articulate.Web/Client`.
3. Check the updated `pnpm-lock.yaml` file.
4. Run the client checks for the affected lane.
5. Run the full lane build and package smoke test.

An Umbraco package update alone leaves the Articulate API client unchanged. Regenerate both lane clients after a shared Articulate route, model, authorization, or OpenAPI change.

### TinyMCE opt-in (dev / test sites only)

TinyMCE.Umbraco is included only when `UseTinyMceUmbraco=true` is set at build time, and only in the two non-packable consumers:

- `docker/src/ArticulateDockerSite.csproj` — packaged test site used by native E2E and Docker
- `src/Articulate.Tests.Website/Articulate.Tests.Website.csproj` — test website

The dist `Articulate.nupkg` and `Articulate.Theme.Sample.nupkg` do **not** include TinyMCE.Umbraco and do **not** reference it; consumers install it separately if they want it.

To enable TinyMCE in the test website (the typical local-dev path), add `<UseTinyMceUmbraco>true</UseTinyMceUmbraco>` to `Directory.Build.props.user` next to your `ArticulatePackageLane` line. CPM picks the right version per lane.

Docker-site TinyMCE opt-in is documented with the Docker command reference in [`docker/README.md`](docker/README.md).

The runtime migration in `src/Articulate/Migrations/Upgrade/V_6_0_0/MigrateArticulateRichText.cs` probes for the TinyMCE assembly via reflection and branches behavior based on whether TinyMCE is installed at runtime — no compile-time reference, so the dist package's detection code works whether or not TinyMCE is present.

Test projects and the test website float; they do not need lock files.

The lock files are restore-time inputs for `<RestoreLockedMode>` and never ship in the published package — both packable `.csproj` files exclude `packages.*.lock.json` via `<Content Remove>`. The [package smoke test](#package-smoke-test) fails the build if a lock file reappears in any `*.nupkg`.

## Package smoke test

`build/smoke-package.mjs` opens each `build/Release/<lane>/*.nupkg` and `*.snupkg`, extracts key files, and verifies the package is well-formed. Each CI matrix job builds one lane, runs its unit tests and inspects its packages. These checks always run.

Fresh-site HTTP E2E tests packaged runtime behaviour separately from archive inspection. Native hosts and optional Docker/Caddy candidates use one shared 11-test suite. Publication and readiness checks prepare the test site. See [CI jobs and E2E](#ci-jobs-and-e2e) for workflow selection and uploads, and the [E2E guide](src/Articulate.Web/Client/e2e/README.md) for local commands.

Run it locally after a build:

```bash
node build/smoke-package.mjs build/Release/v17 build/Release/v18
```

What it checks for `Articulate.<ver>.nupkg`:

- Root files: `LICENSE`, `README.md`, `icon.png`. The package `README.md` is packed from `umbraco-marketplace-readme.md`, the consumer-facing README shared with the Umbraco Marketplace. The repository `README.md` targets GitHub.
- The package `README.md` has no relative links, which nuget.org cannot resolve.
- `.nuspec` parses; `id=Articulate`; has the `net10.0` dependency group with `Umbraco.Cms.Web.Website` + `Umbraco.Cms.Api.Management`.
- Ships only `staticwebassets/` for client assets (no legacy `content/` or `contentFiles/any/{tfm}/` paths).
- Built-in theme assets include `src` and `vendor` files as well as generated `dist` bundles. The Sample RCL package is checked separately.
- `lib/net10.0/`: `Articulate.Web.dll` + `.xml`, `Articulate.dll` + `.xml`.
- `build/`: `Articulate.targets`, `Articulate.props`, and the `Microsoft.AspNetCore.StaticWebAssets*.props` files.
- `umbraco-package.json` parses and declares a back-office entry.
- BackOffice bundles present (entrypoint, articulate-backoffice.js, dashboard, theme-picker, markdown editor) and all four theme preview PNGs (`theme-{material,mini,phantom,vapor}.png`).
- `MarkdownEditor` assets (`md-editor.min.css`, `md-editor.min.js`).
- Each shipped theme (Material, Mini, Phantom, VAPOR) has its `*.min.css` (and the JS bundles that exist).
- `Articulate.dll` contains every embedded resource under `Articulate.Packaging.*` — `author.jpg`, `banner.jpg`, `logo.png`, `package.zip` (Starter Kit installer), `post1.jpg`, `post2.jpg`.
- `Articulate.Web.dll` exposes the `Articulate.Theme://` logical-name prefix (used by `ArticulateThemeRepository.CopyThemeAsync`) and at least 50 occurrences of `App_Plugins_Articulate_Themes_*` (compiled Razor views).
- No `packages.*.lock.json` or `.map` source-map files anywhere in the archive.

What it checks for `Articulate.Theme.Sample.<ver>.nupkg`:

- Root files, no lock files, single `.nuspec` with `id=Articulate.Theme.Sample` and a dependency on `Articulate`.
- `lib/net10.0/Articulate.Theme.Sample.dll` present.
- `staticwebassets/.../Themes/Sample/assets/{css/site.css,js/site.js}` present.

What it checks for `Articulate.<ver>.snupkg`:

- `lib/net10.0/Articulate.Web.pdb` present and non-trivial (> 50 KB).
