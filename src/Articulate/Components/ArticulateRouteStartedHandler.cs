#nullable enable
using Articulate.Routing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Articulate.Components
{
    internal sealed class ArticulateRouteStartedHandler(IArticulateRouteRefreshState routeRefreshState)
        : INotificationHandler<UmbracoApplicationStartedNotification>
    {
        public void Handle(UmbracoApplicationStartedNotification notification) => routeRefreshState.MarkDirty();
    }
}
