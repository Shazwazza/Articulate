# Articulate - Copilot instructions

Articulate is an Umbraco blog engine. One codebase builds two NuGet package lanes on .NET 10: `v17` (Articulate 7.x, Umbraco 17) and `v18` (Articulate 8.x, Umbraco 18).

## Guardrails

- Branch from and open PRs against `develop`. `main` is stale; don't target or push it. Use conventional commit titles, e.g. `fix(routing): ...`, `chore(deps): ...`.
- Never push tags, publish packages, approve deployments or publish GitHub releases unless Shannon asks. Releases follow the `cut-release` skill.
- Every change must work in both lanes. Lane-specific C# uses `#if UMBRACO_18_OR_GREATER`; MSBuild uses `$(ArticulatePackageLane)`. Build and test both lanes.
- Back Office client source lives in `src/Articulate.Web/Client/common/`. CI fails if files are added under `Client/v17/src` or `Client/v18/src`.
- Packable projects use NuGet lock files and CI restores in locked mode. After any package, project reference or `Directory.Packages.props` change, run `build --update-locks` and commit all four `packages.v1*.lock.json` files.
- Don't hand-edit generated files: `Client/common/src/api/**/*.gen.ts` (see BUILD.md "Client API generation"), `.github/workflows/*.lock.yml` (`gh aw compile`), theme and editor `dist/` bundles (gitignored).
- Don't change `version.json` or `version-v18.txt` outside a release.
- The build enforces nullable warnings as errors, code style and StyleCop (one top-level type per file). Fix warnings; don't suppress them without a reason.
- Never point E2E or Docker commands at the `art_v17` or `art_v18` sites.
- The first `build.cs site` run writes a generated `Imaging:HMACSecretKey` into `src/Articulate.Tests.Website/appsettings.json`. Never commit it.

## Build and test

Needs the .NET 10 SDK (`global.json`), Node 24, pnpm 11.19.0 and the `nbgv` global tool. Run from the repo root:

```sh
# Fast loop: build + unit tests, no client (about 30s per lane)
dotnet run --file build/build.cs -- build --configuration Debug --tests --client false --sample false
dotnet run --file build/build.cs -- build --lane v18 --configuration Debug --tests --client false --sample false
# Back Office client: install, type-check, build, lint
dotnet run --file build/build.cs -- client --lane v17
# Release packages + package checks, as CI does
dotnet run --file build/build.cs -- build --lane v17 --sample --clean
node build/smoke-package.mjs build/Release/v17
# HTTP E2E against the Release packages (needs the --sample build)
dotnet run --file build/test.cs -- fresh --lane v17
```

`build/help.md` and `build/test-help.md` are the command references. Unit tests are NUnit + Moq in `src/Articulate.Tests`.

## Layout

- `src/Articulate` - core library (routing, models, services, migrations, BlogML, MetaWeblog).
- `src/Articulate.Web` - packable RCL (`PackageId=Articulate`): themes, Razor views, Back Office client, Markdown editor.
- `src/Articulate.Theme.Sample` - sample theme package for the test sites.
- `src/Articulate.Tests.Website` - local Umbraco site (`build.cs site`).
- `docker/` - container test site; `build/` - build utilities.
- `docs/` - Astro Starlight documentation site published to GitHub Pages (own `package.json` and `pnpm-lock.yaml`, independent of the `src/` client).

## Docs

README.md is for users, DEVELOP.md covers setup and lane compatibility, BUILD.md covers build, CI, lock files and API generation, and CONTRIBUTING.md covers the workflow. The hosted user docs live in `docs/` (https://shazwazza.github.io/Articulate/); DEVELOP.md "Documentation site" covers running and versioning them. Link to these files rather than repeating them. If you change behaviour they describe, update them and these agent files (`.github/copilot-instructions.md`, `.github/instructions/`, `.github/skills/`).

## Reviewing

- Lead with real problems: bugs, lane breaks (code that only compiles or works in one lane), security, missing tests, stale lock files. Mark nits as nits and keep them brief.
- Flag changes to CI, branching, versioning, the SDK, Node/pnpm versions, Umbraco floors or release steps that don't update the matching docs and agent files.
- Flag edits to generated files and new per-lane client source.
