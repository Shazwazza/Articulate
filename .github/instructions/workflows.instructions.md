---
applyTo: ".github/workflows/**,.github/aw/**,.actrc"
---

# GitHub Actions workflows

- `build.yml` is the main CI workflow. It builds, tests and smoke-checks both lanes in a matrix, optionally runs E2E, uploads packages, then offers MyGet and nuget.org pushes behind protected environments. BUILD.md "CI trigger policy" describes it; update that section with any trigger, job or publishing change.
- `docs.yml` builds the Starlight docs in `docs/` and deploys them to GitHub Pages from `develop`. It builds on pull requests that touch `docs/**` or the workflow, and only its deploy job gets `pages: write` and `id-token: write`. BUILD.md "Docs site workflow" describes it.
- `build.yml` has no docs-only skip, so every PR runs both lane builds.
- Pin third-party actions to a full commit SHA with a version comment, as the existing steps do.
- Keep `permissions: contents: read` at the top level and grant extra scopes per job only (the `nuget` job needs `id-token: write` for Trusted Publishing).
- The publishing jobs must stay limited to `Shazwazza/Articulate`, their protected environments and the refs they allow today. Never expose secrets to pull request jobs.
- Artefact upload steps are skipped under `act` (`ACT=true`); keep new upload steps consistent.
- `efficiency-improver.md` is a GitHub Agentic Workflow. Edit the `.md` and regenerate `efficiency-improver.lock.yml` with `gh aw compile`; never hand-edit the lock file.
- `copilot-setup-steps.yml` prepares the Copilot cloud agent. The job must be named `copilot-setup-steps`, and only the default branch's copy is used. Keep it secret-free and in step with the SDK, Node and pnpm versions CI uses.
- Lint workflow changes with [actionlint](https://github.com/rhysd/actionlint). You can run the `build` job locally with `act -W ./.github/workflows/build.yml -j build`.
