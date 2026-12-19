#nullable enable
using Articulate.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using Umbraco.Cms.Web.Common.Routing;
using Umbraco.Cms.Web.Website.Routing;
using Umbraco.Extensions;

namespace Articulate.Components
{
    /// <summary>
    /// Adds Articulate's endpoints to the pipeline, and sets Umbraco's route values for them straight after routing.
    /// </summary>
    public class ArticulatePipelineStartupFilter : IConfigureOptions<UmbracoPipelineOptions>
    {
        /// <inheritdoc/>
        public void Configure(UmbracoPipelineOptions options)
            => options.AddFilter(new UmbracoPipelineFilter(nameof(ArticulatePipelineStartupFilter))
            {
                PostRouting = app => app.Use(SetRouteValuesAsync),
                Endpoints = app => app.UseEndpoints(endpoints =>
                    endpoints.DataSources.Add(endpoints.ServiceProvider.GetRequiredService<ArticulateEndpointDataSource>())),
            });

        // Runs in PostRouting so authorization, output caching and request localization see UmbracoRouteValues before the endpoint runs.
        internal static async Task SetRouteValuesAsync(HttpContext context, RequestDelegate next)
        {
            await PopulateRouteValuesAsync(context);
            await next(context);
        }

        private static async Task PopulateRouteValuesAsync(HttpContext context)
        {
            if (context.GetEndpoint() is not { } endpoint ||
                endpoint.Metadata.GetMetadata<ArticulateRouteRoots>() is not { } roots)
            {
                return;
            }

            IServiceProvider services = context.RequestServices;
            IUmbracoContext umbracoContext = services.GetRequiredService<IUmbracoContextAccessor>().GetRequiredUmbracoContext();
            if (roots.FindContent(umbracoContext) is not { } content)
            {
                return;
            }

            await services.GetRequiredService<IUmbracoVirtualPageRoute>()
                .SetRouteValues(context, content, roots.ControllerActionDescriptor);

            // Umbraco only checks public access for content it routes itself.
            if (context.Features.Get<UmbracoRouteValues>() is not { } routeValues)
            {
                return;
            }

            UmbracoRouteValues? checkedValues = await services.GetRequiredService<IPublicAccessRequestHandler>()
                .RewriteForPublishedContentAccessAsync(context, routeValues);
            if (checkedValues is not null && checkedValues != routeValues)
            {
                context.Features.Set(checkedValues);
                umbracoContext.PublishedRequest = checkedValues.PublishedRequest;
                context.SetEndpoint(new Endpoint(
                    endpoint.RequestDelegate,
                    new EndpointMetadataCollection(checkedValues.ControllerActionDescriptor.EndpointMetadata ?? []),
                    checkedValues.ControllerActionDescriptor.DisplayName));
            }
        }
    }
}
