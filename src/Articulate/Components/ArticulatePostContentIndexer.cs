#if UMBRACO_19_OR_GREATER
#nullable enable
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Extensions;

namespace Articulate.Components
{
    /// <summary>
    /// Makes Articulate post tags and categories free-text searchable (Umbraco 19 indexes tags as exact-match keywords only)
    /// and ranks the post excerpt above body text.
    /// </summary>
    /// <remarks>
    /// note: Umbraco stores each item's indexed fields in umbracoIndexDocument and reuses them on rebuild, so changing
    /// this output needs a migration that deletes the post rows (IIndexDocumentService.DeleteAsync) before rebuilding.
    /// </remarks>
    public class ArticulatePostContentIndexer(IJsonSerializer jsonSerializer) : IContentIndexer
    {
        /// <inheritdoc/>
        public Task<IEnumerable<IndexField>> GetIndexFieldsAsync(IContentBase content, string?[] cultures, bool published, CancellationToken cancellationToken)
        {
            List<IndexField> fields = [];

            // Match the data types rather than post type aliases so custom post types that compose the post properties are covered.
            IProperty[] tagProperties = content.Properties.Where(p =>
                p.PropertyType.DataTypeKey == ArticulateConstants.DataType.ArticulateTagsKey
                || p.PropertyType.DataTypeKey == ArticulateConstants.DataType.ArticulateCategoriesKey).ToArray();
            foreach (IProperty property in tagProperties)
            {
                foreach (string? culture in property.PropertyType.VariesByCulture() ? cultures : [null])
                {
                    if (property.GetValue(culture, null, published) is not string value || string.IsNullOrWhiteSpace(value))
                    {
                        continue;
                    }

                    // Delimited storage is indexed as written: the analyzer splits it on the delimiter.
                    string[] tags = value.DetectIsJson() ? jsonSerializer.Deserialize<string[]>(value) ?? [] : [value];
                    if (tags.Length == 0)
                    {
                        continue;
                    }

                    // Lowest relevance tier (same as body text); the legacy searcher ranked tags/categories below the body.
                    fields.Add(new IndexField(property.Alias, new IndexValue { Texts = tags }, culture, null));
                }
            }

            // The excerpt uses a shared text area data type, so the Articulate tag data types mark the content as a post.
            if (tagProperties.Length > 0 && content.Properties.TryGetValue("excerpt", out IProperty? excerpt))
            {
                foreach (string? culture in excerpt.PropertyType.VariesByCulture() ? cultures : [null])
                {
                    if (excerpt.GetValue(culture, null, published) is string value && !string.IsNullOrWhiteSpace(value))
                    {
                        // Merges with Umbraco's plain-text excerpt field, ranking it between the name and the body.
                        fields.Add(new IndexField(excerpt.Alias, new IndexValue { TextsR3 = [value] }, culture, null));
                    }
                }
            }

            return Task.FromResult<IEnumerable<IndexField>>(fields);
        }
    }
}
#endif
