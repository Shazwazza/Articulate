#nullable enable
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Umbraco.Cms.Web.Common.Routing;

namespace Articulate.Routing
{
    internal sealed class ArticulateEndpointDataSource(
        ArticulateRouter router,
        IActionInvokerFactory actionInvokerFactory,
        IArticulateRouteRefreshState routeRefreshState,
        TimeProvider timeProvider,
        ILogger<ArticulateEndpointDataSource> logger) : EndpointDataSource, IDisposable
    {
        // After attribute routes (0) so a site's own route at the same path wins; the selector policy drops Umbraco's catch-all when Articulate serves.
        internal const int EndpointOrder = 1000;

        private static readonly TimeSpan[] _retryDelays =
        [
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(20),
            TimeSpan.FromSeconds(40),
            TimeSpan.FromSeconds(80),
            TimeSpan.FromSeconds(160),
        ];

        private readonly Lock _lock = new();
        private IReadOnlyList<Endpoint> _endpoints = [];
        private long _builtVersion;
        private int _timedRetries;
        private ITimer? _retry;
        private int _retryVersion;
        private bool _disposed;

        public override IReadOnlyList<Endpoint> Endpoints
        {
            get
            {
                lock (_lock)
                {
                    long currentVersion = routeRefreshState.CurrentVersion;
                    if (_builtVersion != currentVersion)
                    {
                        try
                        {
                            _endpoints = BuildEndpoints();
                            _timedRetries = 0;
                            CancelRetry();
                            logger.LogInformation("Built {Count} Articulate endpoints (route version {Version}).", _endpoints.Count, currentVersion);
                        }
                        catch (Exception ex)
                        {
                            // Throwing here would break routing for the whole site.
                            OnBuildFailed(ex);
                        }

                        _builtVersion = currentVersion;
                    }

                    return _endpoints;
                }
            }
        }

        public override IChangeToken GetChangeToken() => routeRefreshState.GetChangeToken();

        public void Dispose()
        {
            lock (_lock)
            {
                _disposed = true;
                CancelRetry();
            }
        }

        // With TryMatchingEndpointsForAllPages on, Umbraco reserves any path matching a RawText regardless of host,
        // so one site's Articulate route would hide another site's page.
        private static RoutePattern CreatePatternWithoutRawText(string template, ControllerActionDescriptor action)
        {
            RoutePattern parsed = RoutePatternFactory.Parse(
                template,
                new { controller = action.ControllerName, action = action.ActionName },
                parameterPolicies: null);
            return RoutePatternFactory.Pattern(parsed.Defaults, parameterPolicies: null, parsed.PathSegments);
        }

        private void CancelRetry()
        {
            _retry?.Dispose();
            _retry = null;
            _retryVersion++;
        }

        private void OnBuildFailed(Exception ex)
        {
            if (_disposed)
            {
                return;
            }

            if (_retry is not null)
            {
                logger.LogError(ex, "Failed to build Articulate endpoints; keeping the previous {Count}, a retry is already scheduled.", _endpoints.Count);
                return;
            }

            if (_timedRetries >= _retryDelays.Length)
            {
                logger.LogError(ex, "Failed to build Articulate endpoints; keeping the previous {Count} until the next route change.", _endpoints.Count);
                return;
            }

            TimeSpan delay = _retryDelays[_timedRetries++];
            logger.LogError(ex, "Failed to build Articulate endpoints; keeping the previous {Count} and retrying in {Delay}.", _endpoints.Count, delay);
            int version = ++_retryVersion;
            _retry = timeProvider.CreateTimer(_ => Retry(version), null, delay, Timeout.InfiniteTimeSpan);
        }

        private void Retry(int version)
        {
            lock (_lock)
            {
                // A disposed timer's callback can still run; only the retry still scheduled may act.
                if (_retry is null || version != _retryVersion)
                {
                    return;
                }

                CancelRetry();
            }

            // On a thread-pool timer an unhandled exception would end the process.
            try
            {
                routeRefreshState.MarkDirty();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Retrying the Articulate endpoint build failed.");
            }
        }

        private List<Endpoint> BuildEndpoints() =>
            [.. router.BuildRouteTable().Select(route => CreateEndpoint(route.Template, route.Roots))];

        private RouteEndpoint CreateEndpoint(string template, ArticulateRouteRoots roots)
        {
            ControllerActionDescriptor action = roots.ControllerActionDescriptor;

            return new RouteEndpoint(
                InvokeActionAsync,
                CreatePatternWithoutRawText(template, action),
                EndpointOrder,
                new EndpointMetadataCollection([.. action.EndpointMetadata, action, roots]),
                $"articulate:{action.ControllerName}.{action.ActionName}:{template}");
        }

        private async Task InvokeActionAsync(HttpContext context)
        {
            if (context.Features.Get<UmbracoRouteValues>() is not { PublishedRequest.PublishedContent: not null } routeValues)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            // From the route values, not the endpoint: public access may have switched to the login page.
            ControllerActionDescriptor action = routeValues.ControllerActionDescriptor;
            var routeData = new RouteData(context.Request.RouteValues);
            routeData.Values["controller"] = action.ControllerName;
            routeData.Values["action"] = action.ActionName;
            var actionContext = new ActionContext(context, routeData, action);
            await actionInvokerFactory.CreateInvoker(actionContext)!.InvokeAsync();
        }
    }
}
