# Articulate

[![Articulate Build](https://github.com/Shazwazza/Articulate/actions/workflows/build.yml/badge.svg)](https://github.com/Shazwazza/Articulate/actions/workflows/build.yml)

![Articulate](https://raw.githubusercontent.com/Shazwazza/Articulate/develop/assets/Logo.png?raw=true)

> A wonderful Blog engine built on Umbraco

---
_❤️ If you use and like Articulate please consider [becoming a GitHub Sponsor](https://github.com/sponsors/Shazwazza/) ❤️_

## Installation

Choose the package line that matches your Umbraco installation.

### Umbraco 17 and 18 (.NET 10)

- Umbraco 17.7.2 through 17.x: `dotnet add package Articulate --version 7.0.3`
- Umbraco 18.2.2 through 18.x: `dotnet add package Articulate --version 8.0.3`

### Umbraco 13 (.NET 8, maintenance)

Articulate 5.x remains available for existing Umbraco 13 sites. Umbraco 13 security support ended in December 2025 and reaches end of life in December 2026. See the [Umbraco lifecycle page](https://umbraco.com/products/knowledge-center/long-term-support-and-end-of-life/) for the current platform dates.

### Articulate 6.x (deprecated)

Articulate 6.x supports Umbraco 16.5.1 through 16.x on .NET 9 and Umbraco 17.4.0 through 17.x on .NET 10. Articulate 7.0.0 supersedes it from Umbraco 17.7.1; current feature work is on Articulate 7.x and 8.x.

## Features

- Categories and tags
- Themes and custom theme packages
- Multiple archives and author profiles
- Open Live Writer desktop publishing through MetaWeblog (supported, disabled by default)
- Markdown and rich-text posts
- Responsive Markdown editor for browser, phone, and tablet publishing
- Disqus or Giscus comments
- Search and customizable URLs
- BlogML import/export and Disqus export
- Customizable RSS feeds

Articulate provides different authoring clients for different workflows. The Markdown editor is a responsive browser client for quick posts. It uses Umbraco's Back Office OAuth/PKCE sign-in and Management API, so it follows the site's current authentication flow, including 2FA where configured. Open Live Writer is a desktop client that uses the older MetaWeblog XML-RPC protocol and direct username/password validation; it does not use the Back Office OAuth/2FA flow. Keep `Articulate:EnableMetaWeblog` disabled unless an existing desktop workflow needs it.

### Output caching

The RSS feeds and tag pages are output cached only when the site turns on Umbraco's website output cache (`Umbraco:CMS:Website:OutputCache:Enabled`, Umbraco 17.4.0 and later). Articulate does not add output caching on its own, and does not cache when only Delivery API output caching is enabled. When website output caching is on, tag pages are cached for 60 seconds and RSS feeds for 300 seconds. Content changes do not clear these entries, so new, edited, or unpublished posts can take that long to take effect. Preview requests, signed-in users, `Cache-Control: no-store` responses, and sites using Umbraco Basic Auth are never cached.

## Documentation

The [Articulate wiki](https://github.com/Shazwazza/Articulate/wiki) covers:

- [Installation](https://github.com/Shazwazza/Articulate/wiki/Installation)
- [Configuration](https://github.com/Shazwazza/Articulate/wiki/Configuration)
- [Creating blog posts](https://github.com/Shazwazza/Articulate/wiki/Creating-a-blog-post)
- [Themes](https://github.com/Shazwazza/Articulate/wiki/Themes)
- [Markdown editor authentication](https://github.com/Shazwazza/Articulate/wiki/Markdown-Editor-Authentication)
- [Importing](https://github.com/Shazwazza/Articulate/wiki/Importing)
- [Upgrading](https://github.com/Shazwazza/Articulate/wiki/Upgrading)

## Issues and discussions

- [Report an issue](https://github.com/Shazwazza/Articulate/issues)
- [Community discussions](https://forum.umbraco.com/tag/packages)
- [Releases](https://github.com/Shazwazza/Articulate/releases)

## Development

The package includes the backoffice extension and static assets. Local development, source-build, Docker, and CI guidance lives in [DEVELOP.md](DEVELOP.md) and [BUILD.md](BUILD.md). See [CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.

## Copyright and licence

&copy; 2026 Shannon Deminick

This is free software licensed under the [MIT License](http://opensource.org/licenses/MIT).
