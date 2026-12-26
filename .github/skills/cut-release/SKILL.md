---
name: cut-release
description: Cut an Articulate release - set the patch or RTM versions, tag `v<v17 version>`, let CI build every lane, draft the GitHub release notes and hand NuGet approval to Shannon. Use when asked to release, tag, ship or publish a new Articulate version, or to write release notes for one.
---

# Releasing Articulate

One tag ships every lane. The tag is named after the v17 version (`v7.0.3` builds Articulate 7.0.3 for Umbraco 17 and 8.0.3 for Umbraco 18). The `v19` lane (Articulate 9.x, Umbraco 19) ships from the same tag, at the version in `version-v19.txt`. Pushing a `v*` tag runs `.github/workflows/build.yml`, which always runs E2E for tags and then waits for approval in the protected `myget` and `nuget` environments.

Pushing a tag, approving a deployment and publishing a GitHub release are irreversible or public. Do each one only after Shannon confirms it in this session. Push only the tag - never `develop` or `main`.

## 1. Check what's shipping

```sh
git fetch origin --tags
gh release list -R Shazwazza/Articulate -L 5
git log --oneline <last-tag>..origin/develop
```

- Confirm the latest `build.yml` run on `develop` passed: `gh run list -R Shazwazza/Articulate -w build.yml -b develop -L 3`.
- Pick the versions. A patch bumps each lane's patch number (7.0.3 and 8.0.3 -> 7.0.4 and 8.0.4). For a minor or major RTM, ask Shannon.
- Read the Umbraco floors at that commit from `Directory.Packages.props` (`UmbracoCmsPackageVersion` for each lane).

## 2. Create the release commit and tag (local only)

Patch releases are committed on a detached HEAD at the `develop` tip and are not merged back, so `develop` keeps its `-alpha` versions.

```sh
git switch --detach origin/develop
```

Edit these files:

- `version.json` - set `"version"` to the v17 version, e.g. `7.0.4`.
- `version-v18.txt` - set it to the v18 version, e.g. `8.0.4`.
- `version-v19.txt` - set it to the v19 version, e.g. `9.0.0`.
- `README.md` - update both install lines under "Umbraco 17 and 18 (.NET 10)" with the new versions and floors, e.g. `- Umbraco 17.8.3 through 17.x: \`dotnet add package Articulate --version 7.0.4\``.
- `umbraco-marketplace-readme.md` - if the Umbraco floors changed, update "Minimum requirements". This file is packed into the NuGet package as its README, so it has to be right in the release commit.

Optionally check the computed versions with `nbgv get-version -v SemVer2` (expect `7.0.4` with no `-g<sha>` suffix once tagged), then:

```sh
git commit -am "release: set patch versions 7.0.4 and 8.0.4"
git tag -a v7.0.4 -m "Articulate 7.0.4 (Umbraco 17) and 8.0.4 (Umbraco 18)"
```

RTM releases (x.y.0) have used PRs to `develop` instead: one setting the RTM versions (`release: set RTM versions 7.0.0 and 8.0.0`, #587) and one moving `develop` to the next `-alpha` (#588). Confirm the approach with Shannon.

## 3. Push the tag (after confirmation)

```sh
git push origin v7.0.4
gh run list -R Shazwazza/Articulate -w build.yml -L 3
```

`gh run watch` never exits while the `myget` and `nuget` jobs wait for approval, so check job status with `gh run view <id>` instead. The `nuget` job refuses any package version with a `-g<sha>`/`.g<sha>` suffix.

## 4. Draft the release notes

Create a **draft** release so Shannon can review it. Use the `shazwazza-voice` skill if it's available. Follow the shape of recent releases (`gh release view v7.0.3 -R Shazwazza/Articulate`):

- Title `Articulate 7.0.4 and 8.0.4`.
- One opening paragraph saying both packages are built from this tag and summarising the main fixes.
- A table with Package, Umbraco range and install command for each lane.
- Grouped bullet sections with PR and issue links, a thanks line for contributors and reporters, and a "Full changelog" compare link.
- List changes since the previous release only.

```sh
gh release create v7.0.4 -R Shazwazza/Articulate --draft --title "Articulate 7.0.4 and 8.0.4" --notes-file <notes.md>
```

## 5. Hand over

Tell Shannon the run link and draft release link. Shannon approves the `nuget` (and optionally `myget`) deployment from the run's **Review deployments** prompt, checks nuget.org, then publishes the draft.

## 6. Follow up on develop

The release commit isn't on `develop`, so open a PR against `develop` titled like `docs: update README install versions to 7.0.4 and 8.0.4` with the same `README.md` and `umbraco-marketplace-readme.md` changes.
