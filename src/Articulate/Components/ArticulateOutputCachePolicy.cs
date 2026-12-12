#nullable enable
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;

namespace Articulate.Components
{
    /// <summary>
    /// Keeps Umbraco preview and Basic Auth requests out of Articulate's output cache,
    /// mirroring Umbraco's own website output cache policy.
    /// </summary>
    /// <remarks>
    /// Authenticated users are already skipped by ASP.NET's default output cache policy.
    /// </remarks>
    internal sealed class ArticulateOutputCachePolicy : IOutputCachePolicy
    {
        /// <inheritdoc/>
        ValueTask IOutputCachePolicy.CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
        {
            IServiceProvider services = context.HttpContext.RequestServices;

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
            => ValueTask.CompletedTask;
    }
}
