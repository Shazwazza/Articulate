#nullable enable
using Articulate.Attributes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;

namespace Articulate.Controllers
{
    /// <summary>
    /// Renders search results
    /// </summary>
    [ArticulateDynamicRoute]
    public class ArticulateSearchController(
        ILogger<ArticulateSearchController> logger,
        ICompositeViewEngine compositeViewEngine,
        IUmbracoContextAccessor umbracoContextAccessor,
        IPublishedUrlProvider publishedUrlProvider,
        IPublishedValueFallback publishedValueFallback,
        IArticulateSearcher articulateSearcher)
        : ListControllerBase(logger, compositeViewEngine, umbracoContextAccessor, publishedUrlProvider,
            publishedValueFallback)
    {
#if UMBRACO_19_OR_GREATER
        /// <summary>
        /// Used to render the search result listing (virtual node)
        /// </summary>
        /// <param name="term">
        /// The search term
        /// </param>
        /// <param name="p"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(string? term, int? p = null)
        {
            // CMS 19 search always uses the published-content index; legacy index names no longer exist.
            string? indexName = null;
#else
        /// <summary>
        /// Used to render the search result listing (virtual node)
        /// </summary>
        /// <param name="term">
        /// The search term
        /// </param>
        /// <param name="indexName">
        /// The searcher name (optional)
        /// </param>
        /// <param name="p"></param>
        /// <returns></returns>
        public IActionResult Search(string? term, string? indexName = null, int? p = null)
        {
            indexName = SanitizeIndexName(indexName);
#endif

            if (CurrentPage is null)
            {
                logger.LogWarning("ArticulateSearchController.Search: CurrentPage is null, returning 404");
                return NotFound();
            }

            IPublishedContent currentPage = CurrentPage;
            var masterModel = new MasterModel(currentPage, PublishedValueFallback);

            if (term is null)
            {
                return View(
                    "List",
                    CreateListModel(masterModel, new PagerModel(masterModel.PageSize, 0, 0), [], null, indexName));
            }

            if (p is 1)
            {
                return Redirect(AddSearchQuery(masterModel.ArticulateSearchUrl(), term, indexName));
            }

            var pageNumber = p is > 0 ? p.Value : 1;

#if UMBRACO_19_OR_GREATER
            (IEnumerable<IPublishedContent>? searchResult, long totalPosts) = await articulateSearcher.SearchAsync(
                term,
                masterModel.BlogArchiveNode.Id,
                masterModel.PageSize,
                pageNumber - 1);
#else
            IEnumerable<IPublishedContent>? searchResult = articulateSearcher.Search(
                term,
                indexName,
                masterModel.BlogArchiveNode.Id,
                masterModel.PageSize,
                pageNumber - 1,
                out var totalPosts);
#endif

            return GetPagedListView(
                masterModel,
                masterModel.ArticulateSearchUrl(),
                totalPosts,
                pageNumber,
                pager => CreateListModel(masterModel, pager, searchResult ?? [], term, indexName));
        }

#if !UMBRACO_19_OR_GREATER
        private string? SanitizeIndexName(string? indexName)
        {
            if (string.IsNullOrWhiteSpace(indexName))
            {
                return indexName;
            }

            if (!indexName.Equals(
                    Umbraco.Cms.Core.Constants.UmbracoIndexes.InternalIndexName,
                    StringComparison.OrdinalIgnoreCase) &&
                !indexName.Equals(
                    Umbraco.Cms.Core.Constants.UmbracoIndexes.MembersIndexName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return indexName;
            }

            logger.LogWarning(
                "ArticulateSearchController.Search: Blocked access to sensitive index '{IndexName}'",
                indexName);

            return Umbraco.Cms.Core.Constants.UmbracoIndexes.ExternalIndexName;
        }
#endif

        private ListModel CreateListModel(
            MasterModel masterModel,
            PagerModel pager,
            IEnumerable<IPublishedContent> listItems,
            string? term,
            string? indexName) =>
            new(
                masterModel.RootBlogNode,
                pager,
                listItems,
                PublishedValueFallback,
                masterModel.RootBlogNode.Value<string>("searchPageName").IfNullOrWhiteSpace(masterModel.Name))
            {
                SocialUrl = AddSearchQuery(masterModel.ArticulateSearchUrl(includeDomain: true), term, indexName)
            };

        private static string AddSearchQuery(string url, string? term, string? indexName)
        {
            if (!string.IsNullOrWhiteSpace(term))
            {
                url = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(url, "term", term);
            }

            if (!string.IsNullOrWhiteSpace(indexName))
            {
                url = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(url, "indexName", indexName);
            }

            return url;
        }
    }
}
