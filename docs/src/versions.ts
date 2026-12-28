/**
 * Documentation versions.
 *
 * The current docs live in src/content/docs/. Each archived version lives in
 * src/content/docs/<slug>/ and its sidebar in src/content/versions/<slug>.json
 * (maintained by the starlight-versions plugin). See docs/README.md.
 */
export const currentVersion = {
  label: '8.x and 7.x',
} as const;

export interface ArchivedVersion {
  slug: string;
  /** Shown in the version picker and in the banner on every page of this version. */
  label: string;
}

export const archivedVersions: ArchivedVersion[] = [
  {
    slug: '5.x',
    label: '5.x (Umbraco 13)',
  },
];
