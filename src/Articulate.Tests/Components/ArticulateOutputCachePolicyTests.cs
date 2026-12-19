#nullable enable
using Articulate.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Umbraco.Cms.Core.Configuration.Models;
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
            OutputCacheContext cacheContext = CreateCacheContext(inPreview: inPreview);

            await ((IOutputCachePolicy)new ArticulateOutputCachePolicy()).CacheRequestAsync(cacheContext, CancellationToken.None);

            Assert.That(cacheContext.EnableOutputCaching, Is.EqualTo(expectedCaching));
        }

        [Test]
        public async Task Requests_are_not_output_cached_when_website_output_cache_is_disabled()
        {
            OutputCacheContext cacheContext = CreateCacheContext(websiteOutputCacheEnabled: false);

            await ((IOutputCachePolicy)new ArticulateOutputCachePolicy()).CacheRequestAsync(cacheContext, CancellationToken.None);

            Assert.That(cacheContext.EnableOutputCaching, Is.False);
        }

        [Test]
        public async Task Requests_are_not_output_cached_when_basic_auth_is_enabled()
        {
            OutputCacheContext cacheContext = CreateCacheContext(basicAuthEnabled: true);

            await ((IOutputCachePolicy)new ArticulateOutputCachePolicy()).CacheRequestAsync(cacheContext, CancellationToken.None);

            Assert.That(cacheContext.EnableOutputCaching, Is.False);
        }

        [Test]
        public async Task Responses_with_cache_control_no_store_are_not_stored()
        {
            OutputCacheContext cacheContext = CreateCacheContext();
            cacheContext.AllowCacheStorage = true;
            cacheContext.HttpContext.Response.Headers.CacheControl = "no-cache, no-store";

            await ((IOutputCachePolicy)new ArticulateOutputCachePolicy()).ServeResponseAsync(cacheContext, CancellationToken.None);

            Assert.That(cacheContext.AllowCacheStorage, Is.False);
        }

        [Test]
        public async Task Responses_without_no_store_keep_cache_storage_enabled()
        {
            OutputCacheContext cacheContext = CreateCacheContext();
            cacheContext.AllowCacheStorage = true;
            cacheContext.HttpContext.Response.Headers.CacheControl = "public, max-age=60";

            await ((IOutputCachePolicy)new ArticulateOutputCachePolicy()).ServeResponseAsync(cacheContext, CancellationToken.None);

            Assert.That(cacheContext.AllowCacheStorage, Is.True);
        }

        private static OutputCacheContext CreateCacheContext(
            bool websiteOutputCacheEnabled = true,
            bool inPreview = false,
            bool basicAuthEnabled = false)
        {
            Mock<IUmbracoContext> umbracoContext = new();
            umbracoContext.SetupGet(x => x.InPreviewMode).Returns(inPreview);
            IUmbracoContext? context = umbracoContext.Object;
            Mock<IUmbracoContextAccessor> accessor = new();
            accessor.Setup(x => x.TryGetUmbracoContext(out context)).Returns(true);

            Mock<IBasicAuthService> basicAuth = new();
            basicAuth.Setup(x => x.IsBasicAuthEnabled()).Returns(basicAuthEnabled);

            WebsiteSettings settings = new()
            {
                OutputCache = new WebsiteSettings.OutputCacheSettings { Enabled = websiteOutputCacheEnabled },
            };
            Mock<IOptionsMonitor<WebsiteSettings>> options = new();
            options.SetupGet(x => x.CurrentValue).Returns(settings);

            ServiceProvider services = new ServiceCollection()
                .AddSingleton(accessor.Object)
                .AddSingleton(basicAuth.Object)
                .AddSingleton(options.Object)
                .BuildServiceProvider();

            return new OutputCacheContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = services },
                EnableOutputCaching = true,
            };
        }
    }
}
