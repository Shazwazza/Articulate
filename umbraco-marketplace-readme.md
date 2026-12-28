# Articulate

![Articulate](https://raw.githubusercontent.com/Shazwazza/Articulate/develop/assets/Logo.png?raw=true)

> A wonderful Blog engine built on Umbraco

---
_❤️ If you use and like Articulate please consider [becoming a GitHub Sponsor](https://github.com/sponsors/Shazwazza/) ❤️_

## Features

Features include:

- Categories and tags
- Themes
- Multiple archives
- Live Writer support (disabled by default)
- Markdown support
- Post from a mobile device, including photos
- Disqus or Giscus comment support (or build your own)
- Search
- BlogML import/export and Disqus export
- Customizable RSS feeds
- Customizable URLs
- Author profiles

## Minimum requirements

- Umbraco 18.2.1 through 18.x - Articulate version 8.x
- Umbraco 17.7.1 through 17.x - Articulate version 7.x
- Umbraco 16.5.1–16.x on .NET 9 or Umbraco 17.4.0–17.x on .NET 10 - Articulate version 6.x (deprecated; Articulate 7.0.0 supersedes it from Umbraco 17.7.1)
- Umbraco 13 LTS (maintenance) - Articulate 5.x.

## Installation

Install the package line that matches your Umbraco installation:

- Umbraco 17.7.1 through 17.x: `dotnet add package Articulate --version 7.*`
- Umbraco 18.2.1 through 18.x: `dotnet add package Articulate --version 8.*`

See the [Installation guide](https://shazwazza.github.io/Articulate/getting-started/installation/) for the compatibility matrix and older versions.

## Upgrading

Back up your site, database, and media before upgrading.

On Umbraco 17 or 18, install [TinyMCE.Umbraco](https://github.com/ProWorksCorporation/TinyMCE-Umbraco) before first run to keep TinyMCE as your rich-text editor. Without it, Articulate converts the editor to TipTap using its default settings. Existing custom TipTap configuration is preserved.

See [Installation](https://shazwazza.github.io/Articulate/getting-started/installation/) and [Upgrading Articulate](https://shazwazza.github.io/Articulate/guides/upgrading/) for version selection, editor migration, BlogML guidance, and post-upgrade checks.

## Learn more

- [Documentation](https://shazwazza.github.io/Articulate/)
- [Releases](https://github.com/Shazwazza/Articulate/releases)
- [Community discussions](https://forum.umbraco.com/tag/packages)
- [Report an issue](https://github.com/Shazwazza/Articulate/issues)

## Copyright and license

&copy; 2026 Shannon Deminick

Articulate is free software licensed under the [MIT License](https://opensource.org/licenses/MIT).
