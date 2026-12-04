# Articulate E2E tests

Run from the repository root with .NET 10 (.NET 11 for v19), Node 24 and [Client dependencies installed](../src/Articulate.Web/Client/e2e/README.md):

```text
dotnet run --file build/test.cs -- fresh [--lane v17|v18|v19|all]
dotnet run --file build/test.cs -- report --lane v17|v18|v19
dotnet run --file build/test.cs -- help
```

`fresh` defaults to `all`, which runs every lane. Build the selected lane's Release packages with `--sample` first. The runner inspects those archives, restores a copy of the existing packaged-site project outside the checkout, verifies the restored package hashes, and starts it directly with .NET. Each lane has its own temporary database, self-signed certificate, random secret and free loopback HTTPS port. No Docker or browser installation is required.

Preparation publishes and confirms starter content, restarts the host in Production, then verifies that a temporary post appears in `ExternalIndex` (v19: in Articulate's public search, as Umbraco 19 has no `ExternalIndex`) and is removed before testing. The shared suite runs with no retries. The runner stops its own process and deletes its own temporary directory on success or failure. Host logs remain under `.temp/art_e2e_native_<lane>_<id>/`; Playwright reports and test artefacts use the same candidate name under `src/Articulate.Web/Client/e2e-report-*` and `e2e-results-*`. Neither certificate trust stores nor existing sites are changed.

See [CI jobs and E2E](../BUILD.md#ci-jobs-and-e2e) for workflow selection and uploads.

Local `--lane all` runs are sequential and stop on failure. `NODE_BIN` and `DOTNET_BIN` can select existing executables without changing PATH.

`report` opens the newest `fresh` or `docker-test` report for the lane on an available loopback port. Playwright prints the URL. Stop it with Ctrl+C.

`e2e` is the runner `docker-test` calls with its own `--candidate-project` and `--candidate-port`; it is not for direct use.

See the [E2E guide](../src/Articulate.Web/Client/e2e/README.md) for the optional Docker deployment check. E2E never runs against the `art_<lane>` development sites.
