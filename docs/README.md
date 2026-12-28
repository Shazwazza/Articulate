# Articulate docs

The hosted documentation for Articulate, built with [Astro Starlight](https://starlight.astro.build/) and published to https://shazwazza.github.io/Articulate/.

For running the site and how it's published, see [DEVELOP.md](../DEVELOP.md#documentation-site) and [BUILD.md](../BUILD.md#docs-site-workflow). This file covers writing, versions and the brand assets.

## Run it

Needs Node 24 and pnpm (see `.node-version` and `packageManager` in `package.json`). From this folder:

```bash
pnpm install
pnpm run dev       # http://localhost:4321/Articulate/
pnpm run build     # astro check + astro build + internal link validation
pnpm run preview   # serve the built site; search only works here
```

`DOCS_SITE` and `DOCS_BASE` override the site URL and base path (defaults `https://shazwazza.github.io` and `/Articulate`).

## Layout

```text
docs/
  astro.config.mjs        Starlight config: sidebar, plugins, head tags, site and base
  src/versions.ts         Version labels (current and archived)
  src/content/docs/       The latest docs (Articulate 8.x and 7.x)
    5.x/                  Archived Articulate 5.x docs (Umbraco 13)
  src/content/versions/   Sidebar for each archived version (5.x.json)
  src/components/         DictionaryHero, ThemeGallery and the PageTitle override
  src/styles/custom.css   Brand palette, typography and landing page styles
  src/assets/brand/       SVG brand kit (wordmark, icon, full logo, OG image)
  src/assets/images/      Doc screenshots
  src/assets/screenshots/ Theme and Markdown editor screenshots
  public/                 Favicons, OG image, web manifest, BlogML sample files
```

## Writing pages

- Pages are `.mdx` with a `title` and `description` in the front matter. Add new pages to the sidebar in `astro.config.mjs`.
- Link to other pages with **relative links that end in a slash**, such as `../comments/` or `../../reference/configuration/`. Don't use absolute `/guides/...` links: they ignore the base path, and the version plugin doesn't rewrite them, so they would jump out of an archived version.
- Put images in `src/assets/` and import them with `astro:assets` so they're optimized and get sizes and alt text. Write real alt text.
- Follow the docs rules in [`.github/instructions/docs.instructions.md`](../.github/instructions/docs.instructions.md): short plain sentences, spaced hyphens instead of em or en dashes, straight quotes, and check every version, command and path against the repository.
- `pnpm run build` fails on broken internal links (`starlight-links-validator`), so run it before you push.

## Versions

The pages in `src/content/docs/` are the latest docs and show as the current version in the version picker. Archived versions are directories next to them, handled by [`starlight-versions`](https://github.com/HiDeoo/starlight-versions):

- `src/content/docs/<slug>/` holds the pages of an archived version, `src/content/versions/<slug>.json` its sidebar, and `src/assets/{images,screenshots}/<slug>/` its images.
- `src/versions.ts` lists the versions. The labels appear in the version picker and in the banner shown on archived pages.
- Archived pages show a banner that links to the same page in the latest docs, and the search only returns results for the version you're reading.

Articulate 5.x is the only archived version. It was written from the v5.2.2 code, not copied from the newer docs, so a page there only describes what 5.x does. Fix mistakes in it, but don't add features.

To archive the current docs as a new version, for example when Articulate 9.x ships:

1. Add the version to `archivedVersions` in `src/versions.ts` and set the new `currentVersion.label`.
2. Run `pnpm run dev` or `pnpm run build` once. The plugin copies `src/content/docs/` to `src/content/docs/<slug>/`, the referenced images to `src/assets/images/<slug>/` and the sidebar to `src/content/versions/<slug>.json`.
3. Prune the archived pages that no longer apply, update `<slug>.json` to match, and check the links in the copy with a build.
4. Update the latest docs for the new release.

The plugin only copies pages on the first run after a version is added, and it needs at least one archived version in the list. Once a snapshot exists, edit it by hand; changing the latest docs doesn't update it.

## Brand

The brand is built from the existing Articulate assets (the `ã` icon and the `ar·tic·u·late` dictionary wordmark), redrawn as vectors.

| File | Use |
| --- | --- |
| `src/assets/brand/wordmark-light.svg`, `wordmark-dark.svg` | Header logo for light and dark mode |
| `src/assets/brand/icon-light.svg`, `icon-dark.svg` | The `ã` ring icon |
| `src/assets/brand/logo-full-light.svg`, `logo-full-dark.svg` | Wordmark with the pronunciation line |
| `src/assets/brand/og.svg` | Source of `public/og.png`, the social share image |
| `public/favicon.svg`, `favicon.ico`, `apple-touch-icon.png`, `icon-192.png`, `icon-512.png` | Favicon set and web manifest icons |

- **Colour:** the coral from the original icon, `#BD5D5A`, for light mode, and a lighter `#E8837F` for dark mode so it keeps its contrast. The accent palette in `custom.css` is derived from the same hue. Text and link colours are chosen to meet WCAG AA contrast in both modes.
- **Type:** Source Sans 3 for body text and the wordmark, Roboto Slab for headings. Roboto Slab echoes the Vapor theme, which Articulate uses by default. Both ship through `@fontsource-variable` packages, so the site doesn't call a font CDN.
- **SVG text is outlined.** The wordmark, icon and OG image have the text converted to paths, so they render the same anywhere without the fonts installed. To change them, edit the SVGs in a vector editor.
- **Landing page:** `DictionaryHero.astro` lays out the page as a dictionary entry, with the headword, the pronunciation `/ɑrˈtɪkyəˌleɪt/` and two numbered senses.

The original assets in the repository's `assets/` folder aren't modified. The theme screenshots on the landing page are copies of them.

## Credits

Most of the 7.x and 8.x pages started as the wiki that [Gavin Faux](https://github.com/gavinfaux) kept up to date. See [About these docs](src/content/docs/project/about-these-docs.mdx).
