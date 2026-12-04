#nullable enable
#if UMBRACO_19_OR_GREATER
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Querying.Filtering;

namespace Articulate
{
    /// <summary>
    /// Implementation of <see cref="IArticulateSearcher"/> on the Umbraco search abstraction, so it works with any search provider.
    /// Every search word must match, ranked by the provider's default relevance.
    /// </summary>
    /// <remarks>
    /// Opt in with <c>builder.Services.AddUnique&lt;IArticulateSearcher, UmbracoArticulateSearcher&gt;()</c>.
    /// </remarks>
    public class UmbracoArticulateSearcher(
        ISearcherResolver searcherResolver,
        IPublishedContentCache publishedContentCache,
        IVariationContextAccessor variationContextAccessor)
        : IArticulateSearcher
    {
        /// <inheritdoc/>
        public async Task<(IEnumerable<IPublishedContent> Results, long TotalResults)> SearchAsync(
            string term,
            int blogArchiveNodeId,
            int pageSize,
            int pageIndex)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return ([], 0);
            }

            // DoS protection: limit query complexity
            const int maxTermLength = 200;
            const int maxTokenCount = 10;
            IEnumerable<string> searchTerms = term[..Math.Min(term.Length, maxTermLength)]
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(maxTokenCount);

            const string indexAlias = Umbraco.Cms.Core.Constants.Search.IndexAliases.PublishedContent;
            ISearcher? searcher = searcherResolver.GetSearcher(indexAlias);
            Guid? archiveKey = publishedContentCache.GetById(blogArchiveNodeId)?.Key;
            if (searcher is null || archiveKey is null)
            {
                return ([], 0);
            }

            var culture = variationContextAccessor.VariationContext?.Culture;

            // ArticulatePostContentIndexer adds tags and categories to the searched text and ranks the excerpt above the body.
            Umbraco.Cms.Core.Search.Querying.SearchResult result = await searcher.SearchAsync(
                indexAlias,
                query: string.Join(' ', searchTerms),
                filters: [new KeywordFilter(Umbraco.Cms.Core.Constants.Search.FieldNames.ParentId, [archiveKey.Value.ToString("D")], Negate: false)],
                culture: string.IsNullOrWhiteSpace(culture) ? null : culture,
                skip: pageIndex * pageSize,
                take: pageSize);

            return (result.Documents
                .Select(document => publishedContentCache.GetById(document.Id))
                .OfType<IPublishedContent>(), result.Total);
        }
    }
}
#endif
