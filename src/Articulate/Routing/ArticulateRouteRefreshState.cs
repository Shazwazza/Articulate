#nullable enable
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace Articulate.Routing
{
    internal sealed class ArticulateRouteRefreshState(ILogger<ArticulateRouteRefreshState> logger) : IArticulateRouteRefreshState
    {
        private long _currentVersion = 1;
        private CancellationTokenSource _changeTokenSource = new();

        public long CurrentVersion => Interlocked.Read(ref _currentVersion);

        public long MarkDirty()
        {
            var version = Interlocked.Increment(ref _currentVersion);
            CancellationTokenSource previous = Interlocked.Exchange(ref _changeTokenSource, new CancellationTokenSource());

            // ASP.NET rebuilds the routes and its whole matcher inside the token's callbacks. Fired here, that would run in
            // the publish request (or a replica's cache sync), inside its scope. Unsafe: Umbraco's ambient scope must not flow.
            _ = ThreadPool.UnsafeQueueUserWorkItem(Signal, previous, preferLocal: false);
            return version;
        }

        public IChangeToken GetChangeToken() => new CancellationChangeToken(Volatile.Read(ref _changeTokenSource).Token);

        private void Signal(CancellationTokenSource source)
        {
            // Not disposed: a concurrent GetChangeToken may still read its Token.
            try
            {
                source.Cancel();
            }
            catch (Exception ex)
            {
                // On a thread-pool thread an unhandled exception would end the process.
                logger.LogError(ex, "Refreshing Articulate's routes failed.");
            }
        }
    }
}
