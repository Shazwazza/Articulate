import { loadManifestElement } from '@umbraco-cms/backoffice/extension-api';
import { umbExtensionsRegistry } from '@umbraco-cms/backoffice/extension-registry';
import type { ManifestPropertyEditorUi } from '@umbraco-cms/backoffice/property-editor';

// Reuse Umbraco's editor element; the Articulate alias is what ArticulateMarkdownEditorValueConverter keys on.
async function loadUmbracoMarkdownEditor() {
  const alias = 'Umb.PropertyEditorUi.MarkdownEditor';
  const manifest = umbExtensionsRegistry.getByAlias<ManifestPropertyEditorUi>(alias);
  const element = manifest?.element && (await loadManifestElement(manifest.element));
  if (!element) throw new Error(`Umbraco Markdown editor UI '${alias}' is not registered.`);
  return { element };
}

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: 'propertyEditorUi',
    alias: 'Articulate.MarkdownEditor',
    name: 'Articulate Markdown Editor Property Editor UI',
    element: loadUmbracoMarkdownEditor,
    meta: {
      label: 'Articulate Markdown Editor',
      propertyEditorSchemaAlias: 'Umbraco.MarkdownEditor',
      icon: 'icon-code',
      group: '#propertyEditorUIGroups_richContent',
      keywords: ['content', 'article', 'body', 'markdown', 'md', 'articulate', 'blog'],
      supportsReadOnly: true,
      settings: {
        properties: [
          {
            alias: 'preview',
            label: 'Preview',
            description: 'Display a live preview',
            propertyEditorUiAlias: 'Umb.PropertyEditorUi.Toggle',
          },
          {
            alias: 'defaultValue',
            label: 'Default value',
            description: 'If value is blank, the editor will show this',
            propertyEditorUiAlias: 'Articulate.MarkdownEditor',
          },
          {
            alias: 'overlaySize',
            label: 'Overlay Size',
            description: 'Select the width of the overlay.',
            propertyEditorUiAlias: 'Umb.PropertyEditorUi.OverlaySize',
          },
        ],
      },
    },
  },
];
