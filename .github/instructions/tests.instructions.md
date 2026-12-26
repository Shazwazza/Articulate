---
applyTo: "src/Articulate.Tests/**,src/Articulate.Web/Client/e2e/**,src/Articulate.Web/Client/playwright.config.ts,build/test.cs,build/smoke-package.mjs"
---

# Tests

- Unit tests are NUnit with Moq in `src/Articulate.Tests`, mirroring the `src/Articulate` folder layout. Add tests next to the area you change.
- Run unit tests in every lane. Test counts differ between lanes because some files are lane-specific.

  ```sh
  dotnet run --file build/build.cs -- build --configuration Debug --tests --client false --sample false
  dotnet run --file build/build.cs -- build --lane v18 --configuration Debug --tests --client false --sample false
  dotnet run --file build/build.cs -- build --lane v19 --configuration Debug --tests --client false --sample false
  ```

- Lane-specific tests go in `Swagger/V17/` or `Swagger/V18/` (excluded per lane in `Articulate.Tests.csproj`) or behind `#if UMBRACO_18_OR_GREATER` or `#if UMBRACO_19_OR_GREATER`. Assert the external behaviour the lanes share rather than lane-specific type names.
- The HTTP E2E suite (`src/Articulate.Web/Client/e2e/`, Playwright without a browser) runs against packaged sites through `build/test.cs`. Build Release packages with `--sample` first. Tests must clean up the posts and settings they create. See `build/test-help.md` and the e2e README.
- E2E only runs against the throwaway candidates that `build/test.cs` and `docker-test` create. Never target the `art_<lane>` sites.
- `build/smoke-package.mjs` is the package contract. If you add, move or remove shipped files, update its checks.
