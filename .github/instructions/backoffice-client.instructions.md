---
applyTo: "src/Articulate.Web/Client/**"
---

# Back Office client

- Feature source goes in `common/src/`. The `v17/`, `v18/` and `v19/` folders hold only lane package metadata, config and small adapters; CI fails if files appear under `<lane>/src`.
- Lane API differences go through `common/src/lane-adapter.ts`. Keep `legacyDecoratorsPlugin()` in `common/vite.config.ts`.
- `common/src/api/` is generated from the v18 OpenAPI document. Don't hand-edit it; regenerate as described in BUILD.md "Client API generation".
- Use pnpm 11.19.0 and Node 24 (`.node-version`). The workspace enforces a 7-day `minimumReleaseAge`. Only add `minimumReleaseAgeExclude` entries when a security fix needs a newer package, and remove them once they age out.
- `@umbraco-cms/backoffice` must stay on the lane's Umbraco major (`^17.x` in v17, `^18.x` in v18, `^19.x` in v19). Commit `pnpm-lock.yaml` with any `package.json` change.
- Validate each lane you touch, which is normally all of them:

  ```sh
  dotnet run --file build/build.cs -- client --lane v17
  dotnet run --file build/build.cs -- client --lane v18
  dotnet run --file build/build.cs -- client --lane v19
  ```

  `pnpm run check` only type-checks; `build` also runs the decorator transform, and `lint` runs ESLint over `common/src`.
- On Windows, `build.cs client` can't start an npm-installed `pnpm.cmd` shim. If it fails with "cannot find the file specified", run `pnpm install --frozen-lockfile` here, then `pnpm --dir v17 run check`, `build` and `lint` (and the same for `v18` and `v19`).
- `common/vite.config.ts` also builds the theme and Markdown editor `dist/` bundles from `src/Articulate.Web/wwwroot/App_Plugins/Articulate/`.
