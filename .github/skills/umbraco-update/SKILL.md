---
name: umbraco-update
description: Raise Articulate's minimum Umbraco versions for every package lane, usually for an Umbraco security release - NuGet floors, Back Office client floors, lock files and docs together. Use when asked to bump, update or raise Umbraco (or @umbraco-cms/backoffice) versions.
---

# Updating the Umbraco floors

Articulate pins a floor per lane, e.g. `[17.8.3,18.0.0)` for v17, `[18.3.3,19.0.0)` for v18 and `[19.0.0,20.0.0)` for v19. Past examples: #603 (17.7.2 and 18.2.2), #615 (17.8.2 and 18.3.2) and #620 (17.8.3 and 18.3.3). Read their diffs before starting.

Work on a branch from `develop`. The lanes normally move together.

## 1. NuGet floors

In `Directory.Packages.props`, update `UmbracoCmsPackageVersion` for each lane. Leave `UmbracoCodePackageVersion`, `TinyMceUmbracoPackageVersion` and `MarkdigPackageVersion` alone unless restore asks for more: a new Umbraco version can raise transitive minimums and fail restore with NU1605. Raise only the floors it names (#615 raised OpenIddict.Abstractions and the v18 Markdig floor; #620 raised ImageSharp).

The "Security floor for transitive deps" block in `Directory.Packages.props` pins patched versions of packages that Umbraco or OpenIddict pull in, and `Articulate.csproj` and `Articulate.Web.csproj` reference them directly. Check whether the new Umbraco version already requires the patched versions. If it does, remove that floor and its references (#620 dropped `System.Security.Cryptography.Pkcs`/`Xml`). Then add floors for any new advisories that NuGet audit reports, and update the GHSA list in the comment.

## 2. Back Office client floors

In `src/Articulate.Web/Client/`:

- `v17/package.json` and the workspace `package.json` - `@umbraco-cms/backoffice` to `^17.x.y`.
- `v18/package.json` - `@umbraco-cms/backoffice` to `^18.x.y`.
- `v19/package.json` - `@umbraco-cms/backoffice` to `^19.x.y`.
- `pnpm-workspace.yaml` - packages younger than the 7-day `minimumReleaseAge` won't install. Replace the old `@umbraco-cms/backoffice@...` entries in `minimumReleaseAgeExclude` with the new versions, and note in the PR that they can be dropped after 7 days.

Then run `pnpm install` in `src/Articulate.Web/Client` and commit `pnpm-lock.yaml`.

## 3. Lock files

```sh
dotnet run --file build/build.cs -- build --lane v17 --update-locks --clean
```

This refreshes all six `packages.<lane>.lock.json` files and builds v17.

## 4. Docs and examples

- `docker/Dockerfile`: the example ranges in the `UMBRACO_CMS_VERSION` error message and comment.
- `grep -rn "17\.<old>\|18\.<old>\|19\.<old>"` over the repo for anything else. Leave README.md and `umbraco-marketplace-readme.md` alone - they describe released packages and change at release time.

## 5. Validate every lane

```sh
dotnet run --file build/build.cs -- build --lane v17 --sample --clean --tests
node build/smoke-package.mjs build/Release/v17
dotnet run --file build/build.cs -- build --lane v18 --sample --clean --tests
node build/smoke-package.mjs build/Release/v18
dotnet run --file build/build.cs -- build --lane v19 --sample --clean --tests
node build/smoke-package.mjs build/Release/v19
dotnet run --file build/build.cs -- client --lane v17
dotnet run --file build/build.cs -- client --lane v18
dotnet run --file build/build.cs -- client --lane v19
```

Run `dotnet run --file build/test.cs -- fresh --lane all` too if the release notes for the Umbraco version mention routing, content delivery or Back Office auth changes, or add the `e2e` label to the PR.

## 6. Open the PR

Title it like `chore(deps): bump Umbraco to 17.8.3 and 18.3.3`. List the new floors, the advisories they fix (link the GHSA IDs), any transitive floors you raised and why, and the validation commands you ran.
