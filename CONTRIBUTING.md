# Contributing to Articulate

Thanks for helping out! This covers how changes get into Articulate. For setting up a dev environment see [DEVELOP.md](DEVELOP.md), and for the build system, CI and lock files see [BUILD.md](BUILD.md).

## Branches

- `develop` is where all work happens. Branch from it and open your pull request against it.
- `main` and the old `release/*` branches aren't used for current work, so please don't target them.
- Releases are tagged from `develop` by the maintainer. Contributors don't need to change versions.

## Package lanes

One codebase builds three NuGet packages. `v17` and `v18` target .NET 10; `v19` targets .NET 11 and needs its SDK:

| Lane | Package | Umbraco |
|------|---------|---------|
| `v17` | Articulate 7.x | Umbraco 17 |
| `v18` | Articulate 8.x | Umbraco 18 |
| `v19` | Articulate 9.x | Umbraco 19 |

Every change has to build and pass tests in every lane. Where the Umbraco APIs differ, use `#if UMBRACO_18_OR_GREATER` or `#if UMBRACO_19_OR_GREATER` - see the [compatibility notes in DEVELOP.md](DEVELOP.md#compatibility). Back Office client code goes in `src/Articulate.Web/Client/common/`, not in the per-lane folders.

## Before you open a pull request

Run the build and unit tests for every lane from the repo root:

```sh
dotnet run --file build/build.cs -- build --configuration Debug --tests --client false --sample false
dotnet run --file build/build.cs -- build --lane v18 --configuration Debug --tests --client false --sample false
dotnet run --file build/build.cs -- build --lane v19 --configuration Debug --tests --client false --sample false
```

If you changed the Back Office client, run its checks for every lane too:

```sh
dotnet run --file build/build.cs -- client --lane v17
dotnet run --file build/build.cs -- client --lane v18
dotnet run --file build/build.cs -- client --lane v19
```

If you changed themes, packaging or anything that ships, build the Release packages and run the package checks:

```sh
dotnet run --file build/build.cs -- build --lane v17 --sample
node build/smoke-package.mjs build/Release/v17
```

Do the same for `v18` and `v19`. To run the HTTP E2E suite against those packages, see [build/test-help.md](build/test-help.md), or add the `e2e` label to your pull request so CI runs it.

A few more things:

- If you add or change a NuGet package or project reference, regenerate the lock files with `dotnet run --file build/build.cs -- build --lane v17 --update-locks --clean` and commit all of them. CI restores in locked mode and fails if they're stale.
- Don't hand-edit generated files: the API client in `src/Articulate.Web/Client/common/src/api/`, the agentic workflow `.lock.yml` files, or theme `dist/` bundles.
- The build treats nullable warnings as errors and enforces code style and StyleCop (one top-level type per file), so fix warnings as you go.
- Add or update unit tests in `src/Articulate.Tests` for the behavior you change.

## Pull requests

- Use a [conventional commit](https://www.conventionalcommits.org/) style title, like the existing history: `fix(routing): ...`, `feat: ...`, `chore(deps): ...`, `docs: ...`.
- Fill in the pull request template, including the commands you ran.
- CI builds and tests every lane on every pull request.
- Keep docs current. If your change affects something described in the README, DEVELOP.md, BUILD.md, `build/help.md` or the agent docs below, update them in the same pull request.

## AI agents

The repo includes instructions for GitHub Copilot and other agents:

- [`.github/copilot-instructions.md`](.github/copilot-instructions.md) - repo-wide guardrails, build commands and review guidance.
- [`.github/instructions/`](.github/instructions/) - rules for specific areas (C#, tests, Back Office client, themes, workflows, docs).
- [`.github/skills/`](.github/skills/) - step-by-step procedures for releasing and updating Umbraco versions.
- [`.github/workflows/copilot-setup-steps.yml`](.github/workflows/copilot-setup-steps.yml) and [`.github/github-app.yml`](.github/github-app.yml) - environment setup and scripts for the Copilot cloud agent and app.

These follow this file, DEVELOP.md and BUILD.md. If you change how the repo is built, tested, branched or released, update the agent docs too.

## Reporting issues

Please use [GitHub issues](https://github.com/Shazwazza/Articulate/issues) for bugs and the [Umbraco forum](https://forum.umbraco.com/tag/packages) for questions.
