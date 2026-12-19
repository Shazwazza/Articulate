#nullable enable
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Articulate.Components
{
    /// <summary>
    /// Keeps Umbraco preview, Basic Auth, and non-cacheable responses out of Articulate's output cache,
    /// and honors Umbraco's <see cref="WebsiteSettings.OutputCacheSettings.Enabled"/> setting.
    /// </summary>
    /// <remarks>
    /// Authenticated users and <c>Set-Cookie</c> responses are already skipped by ASP.NET's default output cache policy.
    /// </remarks>
    internal sealed class ArticulateOutputCachePolicy : IOutputCachePolicy
    {
        /// <inheritdoc/>
        ValueTask IOutputCachePolicy.CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
        {
            IServiceProvider services = context.HttpContext.RequestServices;

            if (!services.GetRequiredService<IOptionsMonitor<WebsiteSettings>>().CurrentValue.OutputCache.Enabled)
            {
                context.EnableOutputCaching = false;
                return ValueTask.CompletedTask;
            }

            bool inPreview = services.GetRequiredService<IUmbracoContextAccessor>()
                .TryGetUmbracoContext(out IUmbracoContext? umbracoContext) && umbracoContext.InPreviewMode;

            // Basic Auth runs after the output cache has answered, and the cache key doesn't reflect its decision.
            if (inPreview || services.GetRequiredService<IBasicAuthService>().IsBasicAuthEnabled())
            {
                context.EnableOutputCaching = false;
            }

            return ValueTask.CompletedTask;
        }

        /// <inheritdoc/>
        ValueTask IOutputCachePolicy.ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken)
            => ValueTask.CompletedTask;

        /// <inheritdoc/>
        ValueTask IOutputCachePolicy.ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
        {
            if (context.HttpContext.Response.GetTypedHeaders().CacheControl?.NoStore == true)
            {
                context.AllowCacheStorage = false;
            }

            return ValueTask.CompletedTask;
        }
    }
}
