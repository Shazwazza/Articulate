---
applyTo: "**/*.md"
---

# Docs and prose

- Each topic has one home: README.md for users, `umbraco-marketplace-readme.md` for the NuGet and Marketplace page, DEVELOP.md for setup and lane compatibility, BUILD.md for build, CI and lock files, `build/help.md` and `build/test-help.md` for command options, `docker/README.md` for Docker, and CONTRIBUTING.md for the workflow. The user-facing guides and reference live in the hosted docs under `docs/` (see `docs/README.md`); there is no wiki. Link instead of copying.
- `build/help.md` is printed by `build.cs help`, so keep its `### <command>` headings intact.
- `umbraco-marketplace-readme.md` is packed into the NuGet package. It must not contain relative links; the package smoke test fails if it does.
- Check every version, command and path against the repo before writing it.
- Write plainly in short sentences. Use spaced hyphens (` - `) rather than em or en dashes, and straight quotes. Write version ranges as "17.7.2 through 17.x".
- Text published under Shannon's name, such as release notes and README copy, should follow the `shazwazza-voice` skill when it's available.
