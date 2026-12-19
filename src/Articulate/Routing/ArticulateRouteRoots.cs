#nullable enable
using Microsoft.AspNetCore.Mvc.Controllers;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Web;

namespace Articulate.Routing
{
    internal sealed class ArticulateRouteRoots(ControllerActionDescriptor controllerActionDescriptor)
    {
        private readonly Dictionary<int, IReadOnlyList<Domain>> _content = [];

        public ControllerActionDescriptor ControllerActionDescriptor { get; } = controllerActionDescriptor;

        public static Domain? SelectCurrentDomain(IUmbracoContext umbracoContext)
        {
            IDomainCache domains = umbracoContext.Domains;
            return DomainUtilities.SelectDomain(domains.GetAll(false), umbracoContext.CleanedUmbracoUrl, defaultCulture: domains.DefaultCulture);
        }

        public void Add(int contentId, IReadOnlyList<Domain> domains)
            => _content.TryAdd(contentId, domains);

        public bool Serves(Domain? currentDomain) => GetContentId(currentDomain) is not null;

        public int? GetContentId(Domain? currentDomain)
        {
            foreach ((int contentId, IReadOnlyList<Domain> domains) in _content)
            {
                if (MatchesDomain(domains, currentDomain))
                {
                    return contentId;
                }
            }

            return null;
        }

        public IPublishedContent? FindContent(IUmbracoContext umbracoContext) =>
            GetContentId(SelectCurrentDomain(umbracoContext)) is { } contentId
                ? umbracoContext.Content?.GetById(contentId)
                : null;

        private static bool MatchesDomain(IReadOnlyList<Domain> domains, Domain? currentDomain) =>
            currentDomain is null
                ? domains.Count == 0
                : domains.Any(d => ArticulateDomainMatcher.Matches(d, currentDomain));
    }
}
