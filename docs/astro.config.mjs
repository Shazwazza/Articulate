// @ts-check
import starlight from '@astrojs/starlight';
import { defineConfig } from 'astro/config';
import starlightLinksValidator from 'starlight-links-validator';
import starlightVersions from 'starlight-versions';

import { archivedVersions, currentVersion } from './src/versions.ts';

// Where the site is published. GitHub Pages serves this repository at
// https://shazwazza.github.io/Articulate/. To move to a custom domain, set
// DOCS_SITE (for example https://docs.example.com) and DOCS_BASE (/) in the
// docs workflow, or change the defaults below.
const site = process.env.DOCS_SITE ?? 'https://shazwazza.github.io';
const base = process.env.DOCS_BASE ?? '/Articulate';

const siteRoot = `${site.replace(/\/$/, '')}${base === '/' ? '' : base.replace(/\/$/, '')}`;
const repo = 'https://github.com/Shazwazza/Articulate';
const description =
  'Documentation for Articulate, a wonderful blog engine built on Umbraco: install it, publish posts, choose a theme and run more than one blog.';

// https://astro.build/config
export default defineConfig({
  site,
  base,
  trailingSlash: 'always',
  integrations: [
    starlight({
      title: 'Articulate',
      description,
      logo: {
        light: './src/assets/brand/wordmark-light.svg',
        dark: './src/assets/brand/wordmark-dark.svg',
        replacesTitle: true,
      },
      favicon: '/favicon.svg',
      social: [{ icon: 'github', label: 'GitHub', href: repo }],
      editLink: { baseUrl: `${repo}/edit/develop/docs/` },
      customCss: [
        '@fontsource-variable/source-sans-3/wght.css',
        '@fontsource-variable/source-sans-3/wght-italic.css',
        '@fontsource-variable/roboto-slab/wght.css',
        './src/styles/custom.css',
      ],
      components: {
        PageTitle: './src/components/overrides/PageTitle.astro',
      },
      head: [
        { tag: 'link', attrs: { rel: 'icon', href: `${base.replace(/\/$/, '')}/favicon.ico`, sizes: '32x32' } },
        {
          tag: 'link',
          attrs: { rel: 'apple-touch-icon', href: `${base.replace(/\/$/, '')}/apple-touch-icon.png` },
        },
        { tag: 'link', attrs: { rel: 'manifest', href: `${base.replace(/\/$/, '')}/site.webmanifest` } },
        { tag: 'meta', attrs: { name: 'theme-color', content: '#bd5d5a' } },
        { tag: 'meta', attrs: { property: 'og:image', content: `${siteRoot}/og.png` } },
        { tag: 'meta', attrs: { property: 'og:image:width', content: '1200' } },
        { tag: 'meta', attrs: { property: 'og:image:height', content: '630' } },
        {
          tag: 'meta',
          attrs: {
            property: 'og:image:alt',
            content: 'ar·tic·u·late: a wonderful blog engine built on Umbraco.',
          },
        },
        { tag: 'meta', attrs: { name: 'twitter:card', content: 'summary_large_image' } },
        { tag: 'meta', attrs: { name: 'twitter:image', content: `${siteRoot}/og.png` } },
      ],
      sidebar: [
        {
          label: 'Getting started',
          items: [
            'getting-started/introduction',
            'getting-started/installation',
            'getting-started/creating-a-blog-post',
          ],
        },
        {
          label: 'Guides',
          items: [
            'guides/comments',
            'guides/importing',
            'guides/markdown-editor-authentication',
            'guides/open-live-writer',
            'guides/multi-blog-and-routing',
            'guides/upgrading',
          ],
        },
        {
          label: 'Themes',
          items: ['themes/installed-themes', 'themes/creating-a-theme', 'themes/theme-file-structure'],
        },
        {
          label: 'Reference',
          items: ['reference/configuration', 'reference/settings', 'reference/known-issues'],
        },
        {
          label: 'Project',
          items: [
            'project/about-these-docs',
            { label: 'Release notes', link: `${repo}/releases`, attrs: { target: '_blank', rel: 'noopener' } },
            { label: 'Report an issue', link: `${repo}/issues`, attrs: { target: '_blank', rel: 'noopener' } },
          ],
        },
      ],
      plugins: [
        starlightLinksValidator({
          // Pages link to each other with relative links so that a page stays in its own docs version.
          errorOnRelativeLinks: false,
        }),
        starlightVersions({
          current: { label: currentVersion.label },
          versions: archivedVersions.map(({ slug, label }) => ({ slug, label })),
        }),
      ],
    }),
  ],
});
