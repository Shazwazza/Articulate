#nullable enable
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Web.Website.ActionResults;

namespace Articulate.Controllers
{
    /// <summary>
    /// Base controller providing common functionality for listing pages
    /// </summary>
    public abstract class ListControllerBase(
        ILogger<ListControllerBase> logger,
        ICompositeViewEngine compositeViewEngine,
        IUmbracoContextAccessor umbracoContextAccessor,
        IPublishedUrlProvider publishedUrlProvider,
        IPublishedValueFallback publishedValueFallback)
        : RenderController(logger, compositeViewEngine, umbracoContextAccessor)
    {
        protected IUmbracoContextAccessor UmbracoContextAccessor { get; } = umbracoContextAccessor;

        protected IPublishedUrlProvider PublishedUrlProvider { get; } = publishedUrlProvider;

        protected IPublishedValueFallback PublishedValueFallback { get; } = publishedValueFallback;

        protected PagerModel CreateRequestedPager(IMasterModel masterModel, int? p)
            => new(
                PagingHelper.NormalizePageSize(masterModel.PageSize),
                PagingHelper.NormalizePageNumber(p) - 1,
                1);

        /// <summary>
        /// Gets a paged list view for a given posts by author/tags/categories model.
        /// </summary>
        protected IActionResult GetPagedListView(
            IMasterModel masterModel,
            IPublishedContent pageNode,
            IEnumerable<IPublishedContent> listItems,
            long totalPosts,
            int? p)
        {
            ArgumentNullException.ThrowIfNull(masterModel);
            ArgumentNullException.ThrowIfNull(pageNode);
            ArgumentNullException.ThrowIfNull(listItems);

            return GetPagedListView(
                masterModel,
                masterModel.Url(),
                totalPosts,
                p,
                pager => new ListModel(pageNode, pager, listItems, PublishedValueFallback));
        }

        /// <summary>
        /// Gets a paged list view whose paging links point at <paramref name="pageUrl"/>.
        /// </summary>
        private protected IActionResult GetPagedListView(
            IMasterModel masterModel,
            string pageUrl,
            long totalPosts,
            int? p,
            Func<PagerModel, ListModel> createListModel)
        {
            if (!PagingHelper.TryCreatePager(pageUrl, Request.Query, masterModel.PageSize, totalPosts, p, out PagerModel? pager)
                || pager is null)
            {
                return new RedirectToUmbracoPageResult(
                    masterModel.RootBlogNode,
                    PublishedUrlProvider,
                    UmbracoContextAccessor);
            }

            return View("List", createListModel(pager));
        }

        protected bool GetPagerModel(IMasterModel masterModel, long totalPosts, int? p, out PagerModel? pager)
            => PagingHelper.TryCreatePager(masterModel.Url(), Request.Query, masterModel.PageSize, totalPosts, p, out pager);
    }
}
