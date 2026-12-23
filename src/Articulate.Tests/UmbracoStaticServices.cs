#nullable enable
using Examine;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Web;

namespace Articulate.Tests
{
    /// <summary>
    /// Provides the services behind Umbraco's static extension methods, such as <c>content.Url()</c>.
    /// Umbraco keeps the first instances it resolves, so every fixture has to share these.
    /// </summary>
    [SetUpFixture]
    public class UmbracoStaticServices
    {
        internal const string ImageUrl = "https://cdn.example.net/image.jpg";

        private IServiceProvider _originalServiceProvider = null!;
        private ServiceProvider _serviceProvider = null!;

        internal static Mock<IDocumentNavigationQueryService> Navigation { get; } = new();

        internal static Mock<IPublishedContentStatusFilteringService> StatusFilter { get; } = new();

        [OneTimeSetUp]
        public void SetUp()
        {
            _originalServiceProvider = StaticServiceProvider.Instance;

            var publishedUrlProvider = new Mock<IPublishedUrlProvider>();
            publishedUrlProvider
                .Setup(x => x.GetUrl(
                    It.IsAny<IPublishedContent>(),
                    It.IsAny<UrlMode>(),
                    It.IsAny<string?>(),
                    It.IsAny<Uri?>()))
                .Returns((IPublishedContent content, UrlMode mode, string? _, Uri? _) =>
                    (mode == UrlMode.Absolute ? "https://example.com" : string.Empty) +
                    (content.Id == 100 ? "/blog/" : "/news/"));
            publishedUrlProvider
                .Setup(x => x.GetMediaUrl(
                    It.IsAny<IPublishedContent>(),
                    It.IsAny<UrlMode>(),
                    It.IsAny<string?>(),
                    It.IsAny<string>(),
                    It.IsAny<Uri?>()))
                .Returns("/media/image.jpg");

            _serviceProvider = new ServiceCollection()
                .AddSingleton(publishedUrlProvider.Object)
                .AddSingleton(Navigation.Object)
                .AddSingleton(StatusFilter.Object)
                .AddSingleton(Mock.Of<IImageUrlGenerator>(x => x.GetImageUrl(It.IsAny<ImageUrlGenerationOptions>()) == ImageUrl))
                .AddSingleton(Mock.Of<IVariationContextAccessor>())
                .AddSingleton(Mock.Of<IDomainCache>())
                .AddSingleton(Mock.Of<IPublishedContentCache>())
                .AddSingleton(Mock.Of<IMediaNavigationQueryService>())
                .AddSingleton(Mock.Of<IPublishedModelFactory>())
                .AddSingleton(Mock.Of<IPublishedValueFallback>())
                .AddSingleton(Mock.Of<IUserService>())
                .AddSingleton(Mock.Of<IUmbracoContextAccessor>())
                .AddSingleton(Mock.Of<ISiteDomainMapper>())
                .AddSingleton(Mock.Of<ITemplateService>())
                .AddSingleton(Mock.Of<IContentTypeService>())
                .AddSingleton(Mock.Of<IMediaTypeService>())
                .AddSingleton(Mock.Of<IMemberTypeService>())
#if !UMBRACO_18_OR_GREATER
                .AddSingleton(Mock.Of<IFileService>())
#endif
                .AddSingleton(Microsoft.Extensions.Options.Options.Create(new WebRoutingSettings()))
                .AddSingleton(Mock.Of<IExamineManager>())
                .AddSingleton(Mock.Of<IDocumentUrlService>())
                .BuildServiceProvider();

            StaticServiceProvider.Instance = _serviceProvider;
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            _serviceProvider.Dispose();
            StaticServiceProvider.Instance = _originalServiceProvider;
        }

        /// <summary>
        /// Creates published content. Content with ID 100 has the URL <c>/blog/</c>.
        /// </summary>
        internal static IPublishedContent CreateContent(
            int id,
            string name,
            string contentTypeAlias,
            params (string Alias, object Value)[] properties)
        {
            Mock<IPublishedContentType> contentType = new();
            contentType.SetupGet(x => x.ItemType).Returns(PublishedItemType.Content);
            contentType.SetupGet(x => x.Alias).Returns(contentTypeAlias);

            Mock<IPublishedContent> content = new();
            content.SetupGet(x => x.Id).Returns(id);
            content.SetupGet(x => x.Key).Returns(Guid.NewGuid());
            content.SetupGet(x => x.Name).Returns(name);
            content.SetupGet(x => x.UpdateDate).Returns(DateTime.UnixEpoch);
            content.SetupGet(x => x.ItemType).Returns(PublishedItemType.Content);
            content.SetupGet(x => x.ContentType).Returns(contentType.Object);

            foreach ((string alias, object value) in properties)
            {
                contentType.Setup(x => x.GetPropertyType(alias)).Returns(Mock.Of<IPublishedPropertyType>());
                content.Setup(x => x.GetProperty(alias)).Returns(Mock.Of<IPublishedProperty>(x =>
                    x.Alias == alias &&
                    x.HasValue(It.IsAny<string?>(), It.IsAny<string?>()) == true &&
                    x.GetValue(It.IsAny<string?>(), It.IsAny<string?>()) == value));
            }

            return content.Object;
        }
    }
}
