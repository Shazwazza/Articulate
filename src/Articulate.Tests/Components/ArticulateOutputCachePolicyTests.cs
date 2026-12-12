#nullable enable
using Articulate.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Articulate.Tests.Components
{
    [TestFixture]
    public class ArticulateOutputCachePolicyTests
    {
        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task Preview_requests_are_not_output_cached(bool inPreview, bool expectedCaching)
        {
            Mock<IUmbracoContext> umbracoContext = new();
            umbracoContext.SetupGet(x => x.InPreviewMode).Returns(inPreview);
            IUmbracoContext? context = umbracoContext.Object;
            Mock<IUmbracoContextAccessor> accessor = new();
            accessor.Setup(x => x.TryGetUmbracoContext(out context)).Returns(true);

            ServiceProvider services = new ServiceCollection()
                .AddSingleton(accessor.Object)
                .AddSingleton(Mock.Of<IBasicAuthService>())
                .BuildServiceProvider();
            OutputCacheContext cacheContext = new()
            {
                HttpContext = new DefaultHttpContext { RequestServices = services },
                EnableOutputCaching = true,
            };

            await ((IOutputCachePolicy)new ArticulateOutputCachePolicy()).CacheRequestAsync(cacheContext, CancellationToken.None);

            Assert.That(cacheContext.EnableOutputCaching, Is.EqualTo(expectedCaching));
        }
    }
}
