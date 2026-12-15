#nullable enable
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Matching;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Extensions;

namespace Articulate.Routing
{
    /// <summary>
    /// Keeps an Articulate endpoint only when a root serves the request's domain, and drops Umbraco's catch-all
    /// only when a matching Articulate endpoint also accepts the request method (leaving surface form submissions to Umbraco).
    /// </summary>
    internal sealed class ArticulateEndpointSelectorPolicy(
        IUmbracoContextAccessor umbracoContextAccessor,
        IDataProtectionProvider dataProtectionProvider)
        : MatcherPolicy, IEndpointSelectorPolicy
    {
        // Before ASP.NET resolves dynamic routes (int.MinValue + 100), so the catch-all never runs when Articulate serves.
        public override int Order => int.MinValue + 50;

        public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints) =>
            endpoints.Any(x => x.Metadata.GetMetadata<ArticulateRouteRoots>() is not null);

        public Task ApplyAsync(HttpContext httpContext, CandidateSet candidates)
        {
            int catchAllIndex = IndexOfUmbracoCatchAll(candidates);

            // note: surface form posts on Articulate pages get Umbraco's 404 request as CurrentPage, so CurrentUmbracoPage() fails; redirects work.
            bool isSurfaceFormSubmission = catchAllIndex >= 0 && IsSurfaceFormSubmission(httpContext.Request);
            IUmbracoContext? umbracoContext = !isSurfaceFormSubmission && umbracoContextAccessor.TryGetUmbracoContext(out IUmbracoContext? current)
                ? current
                : null;
            Domain? currentDomain = umbracoContext is not null ? ArticulateRouteRoots.SelectCurrentDomain(umbracoContext) : null;
            bool served = false;

            for (int i = 0; i < candidates.Count; i++)
            {
                if (!candidates.IsValidCandidate(i) ||
                    candidates[i].Endpoint.Metadata.GetMetadata<ArticulateRouteRoots>() is not { } roots)
                {
                    continue;
                }

                bool serves = umbracoContext is not null && roots.Serves(currentDomain);
                candidates.SetValidity(i, serves);
                // Keep the catch-all if the method is wrong: ASP.NET rejects that candidate later, leaving no 404 page.
                served |= serves && AcceptsMethod(candidates[i].Endpoint, httpContext.Request.Method);
            }

            if (served && catchAllIndex >= 0)
            {
                candidates.SetValidity(catchAllIndex, false);
            }

            return Task.CompletedTask;
        }

        // Identified as Umbraco's own EagerMatcherPolicy does, so other dynamic routes stay eligible.
        private static int IndexOfUmbracoCatchAll(CandidateSet candidates)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates.IsValidCandidate(i) &&
                    candidates[i].Endpoint is RouteEndpoint { DisplayName: Constants.Web.Routing.DynamicRoutePattern } endpoint &&
                    endpoint.Metadata.GetMetadata<IDynamicEndpointMetadata>() is not null)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool AcceptsMethod(Endpoint endpoint, string method) =>
            endpoint.Metadata.GetMetadata<IHttpMethodMetadata>() is not { HttpMethods.Count: > 0 } metadata ||
            metadata.HttpMethods.Any(x => HttpMethods.Equals(x, method));

        // Validated as Umbraco's transformer does: it routes an invalid token as content, which 404s an Articulate URL.
        private bool IsSurfaceFormSubmission(HttpRequest request) =>
            request.GetUfprt() is { Length: > 0 } ufprt &&
            EncryptionHelper.DecryptAndValidateEncryptedRouteString(dataProtectionProvider, ufprt, out _);
    }
}
