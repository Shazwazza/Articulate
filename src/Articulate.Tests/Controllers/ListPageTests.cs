#nullable enable
using Articulate.Controllers;
using Articulate.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Dictionary;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Templates;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Web.Common.Routing;

namespace Articulate.Tests.Controllers
{
    /// <summary>
    /// Tests that pages listing posts identify and page themselves, not the content item they borrow.
    /// </summary>
    [TestFixture]
    public class ListPageTests
    {
        [TestCase("My Blog", "My Blog")]
        [TestCase("", "Blog root")]
        public void Front_page_is_shared_as_the_blog(string blogTitle, string expectedTitle)
        {
            IPublishedContent root = CreateRoot(blogTitle);
            IPublishedContent archive = UmbracoStaticServices.CreateContent(101, "Articles", ArticulateConstants.ContentType.ArticulateArchive);
            IEnumerable<Guid> children = [archive.Key];
            UmbracoStaticServices.Navigation.Setup(x => x.TryGetChildrenKeys(root.Key, out children)).Returns(true);
            UmbracoStaticServices.StatusFilter.Setup(x => x.FilterAvailable(children, It.IsAny<string?>())).Returns([archive]);

            using var sut = new ArticulateController(
                NullLogger<ArticulateController>.Instance,
                Mock.Of<ICompositeViewEngine>(),
                Mock.Of<IUmbracoContextAccessor>(),
                Mock.Of<IPublishedUrlProvider>(),
                Mock.Of<IPublishedValueFallback>(),
                new UmbracoHelper(Mock.Of<ICultureDictionaryFactory>(), Mock.Of<IUmbracoComponentRenderer>(), Mock.Of<IPublishedContentQuery>()));
            SetRequest(sut, root);

            ListModel model = GetModel(sut.Index(null));

            Assert.Multiple(() =>
            {
                Assert.That(model.Name, Is.EqualTo("Articles"), "Themes still see the archive.");
                Assert.That(model.SocialTitle, Is.EqualTo(expectedTitle));
                Assert.That(model.SocialUrl, Is.EqualTo("https://example.com/blog/"));
            });
        }

        [TestCase(true, "/blog/topics/Cafe%20Latte")]
        [TestCase(false, "/blog/sections/Cafe%20Latte")]
        public void Tag_and_category_pages_use_the_stored_name_and_their_own_url(bool isTag, string expectedPath)
        {
            IPublishedContent root = CreateRoot();
            var post = new PostModel(
                UmbracoStaticServices.CreateContent(
                    102,
                    "Post",
                    ArticulateConstants.ContentType.ArticulateMarkdown,
                    (isTag ? "tags" : "categories", new[] { "Cafe Latte" })),
                Mock.Of<IPublishedValueFallback>());
            using var sut = new ArticulateTagsController(
                NullLogger<ArticulateTagsController>.Instance,
                Mock.Of<ICompositeViewEngine>(),
                Mock.Of<IUmbracoContextAccessor>(),
                Mock.Of<IPublishedUrlProvider>(),
                Mock.Of<IPublishedValueFallback>(),
                null!,
                new ArticulateTagService(
                    new StubTagRepository(post),
                    Mock.Of<ICoreScopeProvider>(),
                    NullLoggerFactory.Instance,
                    Mock.Of<IEventMessagesFactory>()),
                Mock.Of<ITagQuery>());
            SetRequest(sut, root, "?p=2");

            ListModel model = GetModel(isTag ? sut.Tags("cafe latte", 2) : sut.Categories("cafe latte", 2));

            Assert.Multiple(() =>
            {
                Assert.That(model.Name, Is.EqualTo("Cafe Latte"));
                Assert.That(model.SocialUrl, Is.EqualTo("https://example.com" + expectedPath));
                Assert.That(model.Pages!.NextUrl, Is.EqualTo(expectedPath + "?p=3"));
            });
        }

        [Test]
        public async Task Search_results_use_the_configured_name_and_search_url()
        {
            using ArticulateSearchController sut = CreateSearchController("?term=coffee&p=2");

            ListModel model = GetModel(await SearchAsync(sut, "coffee", null, 2));

            Assert.Multiple(() =>
            {
                Assert.That(model.Name, Is.EqualTo("Found posts"));
                Assert.That(model.SocialUrl, Is.EqualTo("https://example.com/blog/find?term=coffee"));
                Assert.That(model.Pages!.NextUrl, Is.EqualTo("/blog/find?p=3&term=coffee"));
                Assert.That(model.Pages.PreviousUrl, Is.EqualTo("/blog/find?term=coffee"));
            });
        }

        [TestCase(null, "/blog/find?term=coffee")]
#if !UMBRACO_19_OR_GREATER
        [TestCase("PostIndex", "/blog/find?term=coffee&indexName=PostIndex")]
#endif
        public async Task First_search_page_redirects_to_the_search_url(string? indexName, string expectedUrl)
        {
            using ArticulateSearchController sut = CreateSearchController();

            var result = await SearchAsync(sut, "coffee", indexName, 1) as RedirectResult;

            Assert.That(result?.Url, Is.EqualTo(expectedUrl));
        }

        private static Task<IActionResult> SearchAsync(ArticulateSearchController sut, string term, string? indexName, int page) =>
#if UMBRACO_19_OR_GREATER
            sut.Search(term, page);
#else
            Task.FromResult(sut.Search(term, indexName, page));
#endif

        private static ArticulateSearchController CreateSearchController(string query = "")
        {
            IPublishedContent root = CreateRoot();
            IPublishedContent archive = UmbracoStaticServices.CreateContent(101, "Articles", ArticulateConstants.ContentType.ArticulateArchive);
            IEnumerable<Guid> children = [archive.Key];
            UmbracoStaticServices.Navigation.Setup(x => x.TryGetChildrenKeys(root.Key, out children)).Returns(true);
            UmbracoStaticServices.StatusFilter.Setup(x => x.FilterAvailable(children, It.IsAny<string?>())).Returns([archive]);

            Mock<IArticulateSearcher> searcher = new();
#if UMBRACO_19_OR_GREATER
            searcher
                .Setup(x => x.SearchAsync(It.IsAny<string>(), archive.Id, It.IsAny<int>(), It.IsAny<int>()))
                .ReturnsAsync((Enumerable.Empty<IPublishedContent>(), 3L));
#else
            long total = 3;
            searcher
                .Setup(x => x.Search(It.IsAny<string>(), It.IsAny<string?>(), archive.Id, It.IsAny<int>(), It.IsAny<int>(), out total))
                .Returns([]);
#endif

            var sut = new ArticulateSearchController(
                NullLogger<ArticulateSearchController>.Instance,
                Mock.Of<ICompositeViewEngine>(),
                Mock.Of<IUmbracoContextAccessor>(),
                Mock.Of<IPublishedUrlProvider>(),
                Mock.Of<IPublishedValueFallback>(),
                searcher.Object);
            SetRequest(sut, root, query);
            return sut;
        }

        private static IPublishedContent CreateRoot(string blogTitle = "My Blog") =>
            UmbracoStaticServices.CreateContent(
                100,
                "Blog root",
                ArticulateConstants.ContentType.Articulate,
                ("blogTitle", blogTitle),
                ("pageSize", 1),
                ("tagsUrlName", "topics"),
                ("categoriesUrlName", "sections"),
                ("searchUrlName", "find"),
                ("searchPageName", "Found posts"));

        private static void SetRequest(Controller controller, IPublishedContent currentPage, string query = "")
        {
            DefaultHttpContext httpContext = new();
            httpContext.Request.QueryString = new QueryString(query);
            httpContext.Features.Set(new UmbracoRouteValues(
                Mock.Of<IPublishedRequest>(x => x.PublishedContent == currentPage),
                null!));
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        }

        private static ListModel GetModel(IActionResult result)
        {
            Assert.That(result, Is.InstanceOf<ViewResult>());
            return (ListModel)((ViewResult)result).Model!;
        }

        // Moq cannot implement the repository's internal members.
        private sealed class StubTagRepository(PostModel post) : IArticulateTagRepository
        {
            public PostsByTagModel GetContentByTag(
                UmbracoHelper helper, IMasterModel masterModel, string tag, string tagGroup, string baseUrlName, long page, long pageSize) =>
                new([post], tag, "/unused", 3);

            public IEnumerable<PostsByTagModel> GetContentByTags(
                UmbracoHelper helper, ITagQuery tagQuery, IMasterModel masterModel, string tagGroup, string baseUrlName) => [];

            IEnumerable<string> IArticulateTagRepository.GetAllCategories(IMasterModel masterModel) => [];

            IEnumerable<string> IArticulateTagRepository.GetAllTags(string rootPath, string tagGroup) => [];

            IEnumerable<ArticulateTagInfo> IArticulateTagRepository.GetAllTagInfos(string rootPath, string tagGroup) => [];
        }
    }
}
