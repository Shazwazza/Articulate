#nullable enable
using Articulate.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Articulate.Tests.Routing
{
    [TestFixture]
    public class ArticulateRouteRefreshStateTests
    {
        private static ArticulateRouteRefreshState CreateSut() => new(NullLogger<ArticulateRouteRefreshState>.Instance);

        [Test]
        public void CurrentVersion_is_one_by_default()
        {
            ArticulateRouteRefreshState sut = CreateSut();

            Assert.That(sut.CurrentVersion, Is.EqualTo(1));
        }

        [Test]
        public void MarkDirty_increments_and_returns_current_version()
        {
            ArticulateRouteRefreshState sut = CreateSut();

            long version = sut.MarkDirty();

            Assert.That(version, Is.EqualTo(2));
            Assert.That(sut.CurrentVersion, Is.EqualTo(version));
        }

        [Test]
        public void MarkDirty_fires_the_change_token_without_the_callers_ambient_state()
        {
            var ambientScope = new AsyncLocal<string?> { Value = "publish scope" };
            ArticulateRouteRefreshState sut = CreateSut();
            using var fired = new ManualResetEventSlim();
            string? seen = "not fired";
            _ = sut.GetChangeToken().RegisterChangeCallback(_ =>
            {
                seen = ambientScope.Value;
                fired.Set();
            }, null);

            sut.MarkDirty();

            Assert.That(fired.Wait(5000), Is.True);
            Assert.That(seen, Is.Null);
        }
    }
}
