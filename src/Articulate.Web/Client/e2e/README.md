# HTTP E2E tests

One Playwright suite tests the packaged application through HTTP, without a browser. It runs on throwaway sites that the test tools create and delete: native hosts in CI, and optionally Docker containers behind Caddy. Tests delete their own posts and restore complete root configuration after each test.

Install the client dependencies once:

```sh
pnpm --dir src/Articulate.Web/Client install --frozen-lockfile
```

## Run on a fresh native site

Build the selected Release packages first, including the sample theme, then run:

```sh
dotnet run --file build/test.cs -- fresh --lane v17
dotnet run --file build/test.cs -- fresh --lane v18
dotnet run --file build/test.cs -- fresh --lane v19
```

`--lane all` runs every lane in turn and stops on the first failure. CI runs the suite in separate jobs after package builds. See [CI jobs and E2E](../../../../BUILD.md#ci-jobs-and-e2e) for workflow selection and uploads.

The runner reuses `docker/src/ArticulateDockerSite.csproj` as a normal .NET application outside the checkout. It inspects the exact packages and verifies their restored hashes. Each host has an owned temporary database, self-signed certificate, random secret and free loopback HTTPS port. No Docker client, browser installation or certificate-store change is required.

Preparation publishes and confirms starter content, restarts the host in Production, then publishes one temporary post. It waits for that post's exact key in `ExternalIndex` through Umbraco's Examine query API (on v19, which has no `ExternalIndex`, until Articulate's search returns it), deletes it and verifies removal. Each native readiness wait uses a 180-second timeout. The runner stops its owned process and deletes its temporary directory on success or failure. Host logs remain in `.temp/art_e2e_native_<lane>_<id>/`; Playwright reports and test artefacts use the candidate name in `e2e-report-*` and `e2e-results-*`. Open the newest report with `dotnet run --file build/test.cs -- report --lane <lane>`.

`NODE_BIN` and `DOTNET_BIN` can select existing executables.

## Optional Docker deployment check

`dotnet run --file docker/run.cs -- docker-test --lane all --reuse-packages` runs the same suite on disposable containers behind Caddy. Omit `--reuse-packages` to build packages first. Each lane gets a unique Compose project, volumes, image tag and available loopback ports. Cleanup removes only those candidate resources.

Playwright accepts only these tool-owned candidates, never the `art_<lane>` development sites. Certificate checks are disabled only for Playwright requests. Tests run with one worker and no retries. The suite does not reload the app cache or restart the site; candidate setup and Production readiness happen before E2E starts.

Check the test types:

```sh
pnpm --dir src/Articulate.Web/Client/v17 exec tsc --ignoreConfig --noEmit --strict --target ES2022 --module NodeNext --moduleResolution NodeNext --types node ../e2e/publishing-rss.spec.ts ../e2e/giscus-theme.spec.ts
```

## Coverage

The site needs a published Articulate root, its Articles archive and the VAPOR theme. Test names in `e2e/*.spec.ts` list what is covered. Search tests do not cover other themes or distinguish AND from OR queries. RSS tests do not check feed freshness after unpublish.
