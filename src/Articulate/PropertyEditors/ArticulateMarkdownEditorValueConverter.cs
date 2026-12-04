#nullable enable
using Articulate.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Templates;
using UmbracoMarkdownConverter = Umbraco.Cms.Core.Strings.IMarkdownToHtmlConverter;

namespace Articulate.PropertyEditors
{
    /// <summary>
    /// Value converter for the Articulate Markdown editor.
    /// </summary>
    public class ArticulateMarkdownEditorValueConverter(
        HtmlLocalLinkParser localLinkParser,
        HtmlUrlParser urlParser,
        UmbracoMarkdownConverter umbracoMarkdownConverter,
        IArticulateMarkdownConverter articulateMarkdownConverter)
        : MarkdownEditorValueConverter(localLinkParser, urlParser, umbracoMarkdownConverter)
    {
        /// <inheritdoc/>
        public override bool IsConverter(IPublishedPropertyType propertyType)

            // The Articulate UI alias (client markdown-editor/manifests.ts) separates these from plain Umbraco Markdown properties on the same data editor.
            => propertyType.EditorUiAlias.Equals(ArticulateConstants.DataType.ArticulateMarkdownEditor) ||
               propertyType.EditorAlias.Equals(ArticulateConstants.DataType.ArticulateMarkdownEditor);

        /// <inheritdoc/>
        public override object ConvertIntermediateToObject(
            IPublishedElement owner,
            IPublishedPropertyType propertyType,
            PropertyCacheLevel referenceCacheLevel,
            object? inter,
            bool preview)
        {
            var md = inter as string;
            return new HtmlEncodedString(inter is null
                ? string.Empty
                : articulateMarkdownConverter.ToHtml(md ?? string.Empty));
        }
    }
}
