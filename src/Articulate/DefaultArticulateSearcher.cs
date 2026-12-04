#nullable enable
#if UMBRACO_19_OR_GREATER
using System.Globalization;
using System.Text;
using Examine;
using Examine.Search;
using Lucene.Net.QueryParsers.Classic;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Search.Querying.Filtering;
using Umbraco.Cms.Search.Provider.Examine.Configuration;
using Umbraco.Cms.Search.Provider.Examine.Helpers;
using Umbraco.Cms.Search.Provider.Examine.Services;

namespace Articulate
{
    /// <summary>
    /// Default implementation of <see cref="IArticulateSearcher"/>, on the Examine search provider that the Umbraco.Cms package includes.
    /// Keeps the Articulate 7 and 8 search behaviour: any search word can match, ranked by weighted fields,
    /// with headings and the excerpt ranked by the provider's text tiers.
    /// </summary>
    /// <remarks>
    /// note: finds nothing when another search provider serves the published-content index; such sites register
    /// <see cref="UmbracoArticulateSearcher"/> instead.
    /// </remarks>
#pragma warning disable CS0618 // note: the only base constructor takes the obsolete IStopWordDetector (removed in Umbraco 21); it only affects the query, which this searcher leaves null.
    public class DefaultArticulateSearcher(
        IExamineManager examineManager,
        IOptions<SearcherOptions> searcherOptions,
        IActiveIndexManager activeIndexManager,
        IStopWordDetector stopWordDetector,
        IPublishedContentCache publishedContentCache,
        IVariationContextAccessor variationContextAccessor)
        : Searcher(examineManager, searcherOptions, activeIndexManager, stopWordDetector), IArticulateSearcher
#pragma warning restore CS0618
    {
        private static readonly string[] AllTiers = ["texts", "textsr1", "textsr2", "textsr3"];

        // note: each field lists only the text tiers its indexer fills (name in R1, TextBox/TextArea in Texts, HTML headings in R1-R3,
        // ArticulatePostContentIndexer's tags/categories in Texts and excerpt in R3); recheck if Umbraco's property value handlers change.
        private static readonly (string Field, int Weight, string[] Tiers)[] SearchFields =
        [
            (Umbraco.Cms.Core.Constants.Search.FieldNames.Name, 3, ["textsr1"]),
            ("umbracoUrlName", 3, ["texts"]),
            ("markdown", 2, AllTiers),
            ("richText", 2, AllTiers),
            ("excerpt", 2, ["texts", "textsr3"]),
            ("tags", 1, ["texts"]),
            ("categories", 1, ["texts"]),
        ];

        /// <inheritdoc/>
        public async Task<(IEnumerable<IPublishedContent> Results, long TotalResults)> SearchAsync(
            string term,
            int blogArchiveNodeId,
            int pageSize,
            int pageIndex)
        {
            Guid? archiveKey = publishedContentCache.GetById(blogArchiveNodeId)?.Key;
            if (string.IsNullOrWhiteSpace(term) || archiveKey is null)
            {
                return ([], 0);
            }

            var culture = variationContextAccessor.VariationContext?.Culture;

            // A null query skips the provider's all-words clause; the any-word filter replaces it.
            Umbraco.Cms.Core.Search.Querying.SearchResult result = await SearchAsync(
                Umbraco.Cms.Core.Constants.Search.IndexAliases.PublishedContent,
                query: null,
                filters:
                [
                    new KeywordFilter(Umbraco.Cms.Core.Constants.Search.FieldNames.ParentId, [archiveKey.Value.ToString("D")], Negate: false),
                    new AnyWordFilter(term),
                ],
                culture: string.IsNullOrWhiteSpace(culture) ? null : culture,
                skip: pageIndex * pageSize,
                take: pageSize);

            return (result.Documents
                .Select(document => publishedContentCache.GetById(document.Id))
                .OfType<IPublishedContent>(), result.Total);
        }

        /// <summary>
        /// Builds the weighted Lucene query: the words as a phrase (when more than one), then each word exact and as a prefix,
        /// in each text tier a field fills. Each clause's legacy weight is multiplied by its tier boost.
        /// </summary>
        internal static string BuildQuery(string term, IReadOnlyList<(string Suffix, float Boost)> tiers)
        {
            // DoS protection: limit query complexity
            const int maxTermLength = 200;
            const int maxTokenCount = 10;

            const int phraseBoost = 5;
            const int wordBoost = 2;

            var rawWords = term[..Math.Min(term.Length, maxTermLength)]
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(maxTokenCount)
                .ToArray();
            var words = rawWords.Select(QueryParserBase.Escape).ToArray();

            // A one-word phrase is the same query as the exact-word clause.
            var phrase = rawWords.Length > 1 ? QueryParserBase.Escape(string.Join(' ', rawWords)) : null;

            var query = new StringBuilder("+(");
            foreach ((var field, var weight, var fieldTiers) in SearchFields)
            {
                foreach ((var suffix, var boost) in tiers.Where(tier => fieldTiers.Contains(tier.Suffix)))
                {
                    var name = FieldNameHelper.FieldName(field, suffix);
                    if (phrase is not null)
                    {
                        _ = query.Append(CultureInfo.InvariantCulture, $"{name}:\"{phrase}\"^{weight * phraseBoost * boost} ");
                    }

                    foreach (var word in words)
                    {
                        _ = query.Append(CultureInfo.InvariantCulture, $"{name}:{word}^{weight * wordBoost * boost} ");
                        _ = query.Append(CultureInfo.InvariantCulture, $"{name}:{word}*^{boost} ");
                    }
                }
            }

            return query.Append(')').ToString();
        }

        /// <inheritdoc/>
        protected override void AddCustomFilter(IBooleanOperation searchQuery, Filter filter, string? culture, string? segment)
        {
            if (filter is AnyWordFilter anyWord)
            {
                // note: the provider's Constants.FieldValues is internal, so its text tier suffixes are copied here.
                (string Suffix, float Boost)[] tiers =
                [
                    ("texts", 1f),
                    ("textsr1", SearcherOptions.BoostFactorTextR1),
                    ("textsr2", SearcherOptions.BoostFactorTextR2),
                    ("textsr3", SearcherOptions.BoostFactorTextR3),
                ];
                _ = searchQuery.And().NativeQuery(BuildQuery(anyWord.Term, tiers));
                return;
            }

            base.AddCustomFilter(searchQuery, filter, culture, segment);
        }

        private sealed record AnyWordFilter(string Term) : Filter("articulate_any_word", Negate: false);
    }
}
#else
using System.Collections.Frozen;
using System.Text;
using Examine;
using Examine.Search;
using Lucene.Net.QueryParsers.Classic;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;

namespace Articulate
{
    /// <summary>
    /// Default implementation of <see cref="IArticulateSearcher"/>.
    /// </summary>
    public class DefaultArticulateSearcher(
        IUmbracoContextAccessor umbracoContextAccessor,
        IExamineManager examineManager)
        : IArticulateSearcher
    {
        [ThreadStatic]
        private static StringBuilder? _sSharedStringBuilder;

        // Static to avoid allocating a new Dictionary on every search call.
        private static readonly FrozenDictionary<string, int> SearchFields = new Dictionary<string, int>
        {
            { "markdown", 2 },
            { "richText", 2 },
            { "nodeName", 3 },
            { "tags", 1 },
            { "categories", 1 },
            { "umbracoUrlName", 3 },
        }.ToFrozenDictionary();

        /// <inheritdoc/>
        public IEnumerable<IPublishedContent> Search(
            string term,
            string? indexName,
            int blogArchiveNodeId,
            int pageSize,
            int pageIndex,
            out long totalResults)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                totalResults = 0;
                return [];
            }

            // DoS protection: limit query complexity
            const int maxTermLength = 200;
            const int maxTokenCount = 10;

            if (term.Length > maxTermLength)
            {
                term = term[..maxTermLength];
            }

            var splitSearch = term.Split([' '], StringSplitOptions.RemoveEmptyEntries);

            if (splitSearch.Length > maxTokenCount)
            {
                splitSearch = splitSearch[..maxTokenCount];
            }

            var escapedTerm = QueryParserBase.Escape(term);

            // The fields to search on and their 'weight' (importance)
            FrozenDictionary<string, int> fields = SearchFields;

            // The multipliers for match types
            const int exactMatch = 5;
            const int termMatch = 2;

            _sSharedStringBuilder ??= new StringBuilder();
            StringBuilder fieldQuery = _sSharedStringBuilder;
            fieldQuery.Clear();

            // build field query
            foreach (KeyValuePair<string, int> field in fields)
            {
                // full exact match (which has a higher boost)
                _ = fieldQuery.Append($"{field.Key}:\"{escapedTerm}\"^{field.Value * exactMatch}");
                _ = fieldQuery.Append(' ');

                // NOTE: Phrase match wildcard isn't really supported unless you use the Lucene
                // API like ComplexPhraseWildcardSomethingOrOther...
                // split match
                foreach (var s in splitSearch)
                {
                    var escapedSplitTerm = QueryParserBase.Escape(s);

                    // match on each term, no wildcard, higher boost
                    _ = fieldQuery.Append($"{field.Key}:{escapedSplitTerm}^{field.Value * termMatch}");
                    _ = fieldQuery.Append(' ');

                    // match on each term, with wildcard
                    _ = fieldQuery.Append($"{field.Key}:{escapedSplitTerm}*");
                    _ = fieldQuery.Append(' ');
                }
            }

            indexName = string.IsNullOrWhiteSpace(indexName)
                ? Umbraco.Cms.Core.Constants.UmbracoIndexes.ExternalIndexName
                : indexName;

            if (!examineManager.TryGetIndex(indexName, out IIndex? index) || index is null)
            {
                // Unknown index - return empty results rather than 500
                totalResults = 0;
                return [];
            }

            ISearcher searcher = index.Searcher;

            IBooleanOperation criteria = searcher.CreateQuery()
                .Field("parentID", blogArchiveNodeId)
                .And()
                .NativeQuery($" +({fieldQuery})");

            ISearchResults searchResult = criteria.Execute(QueryOptions.SkipTake(pageIndex * pageSize, pageSize));

            IEnumerable<PublishedSearchResult> result = searchResult
                .ToPublishedSearchResults(umbracoContextAccessor.GetRequiredUmbracoContext().Content);
            totalResults = searchResult.TotalItemCount;

            return result.Select(x => x.Content);
        }
    }
}
#endif
