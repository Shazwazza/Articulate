## Summary

<!-- What does this change and why? Link any issue it fixes, e.g. "Fixes #123". -->

## Validation

<!-- The commands you ran and their results. Every lane, please. -->

```sh
dotnet run --file build/build.cs -- build --configuration Debug --tests --client false --sample false
dotnet run --file build/build.cs -- build --lane v18 --configuration Debug --tests --client false --sample false
dotnet run --file build/build.cs -- build --lane v19 --configuration Debug --tests --client false --sample false
```

## Checklist

- [ ] Targets `develop`
- [ ] Builds and passes unit tests in every lane (`v17`, `v18` and `v19`)
- [ ] Back Office client checks pass for every lane, if the client changed (`build.cs client --lane v17`, `v18` and `v19`)
- [ ] NuGet lock files regenerated, if package or project references changed
- [ ] Tests added or updated for the changed behavior
- [ ] Docs updated (README, DEVELOP.md, BUILD.md, `build/help.md`), if behavior or commands changed
- [ ] Agent docs updated (`.github/copilot-instructions.md`, `.github/instructions/`, `.github/skills/`, `.github/github-app.yml`, `copilot-setup-steps.yml`), if build, test, CI, branching, versioning or release steps changed
