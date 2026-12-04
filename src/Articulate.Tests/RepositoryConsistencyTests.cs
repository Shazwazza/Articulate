#nullable enable
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;

namespace Articulate.Tests
{
    /// <summary>
    /// Pins values that live in more than one language or file, so a change to one side fails here.
    /// </summary>
    [TestFixture]
    public class RepositoryConsistencyTests
    {
        private static readonly string Repo = FindRepo();

        [Test]
        public void Backoffice_manifest_registers_the_alias_the_value_converter_keys_on()
        {
            var manifest = File.ReadAllText(Path.Combine(Repo, "src/Articulate.Web/Client/common/src/packages/articulate-markdown-editor/property-editors/markdown-editor/manifests.ts"));

            Assert.That(manifest, Does.Contain($"alias: '{ArticulateConstants.DataType.ArticulateMarkdownEditor}'"));
        }

        [Test]
        public void Each_lane_backoffice_client_targets_its_Umbraco_major()
        {
            var props = XDocument.Load(Path.Combine(Repo, "Directory.Packages.props"));
            var lanes = Directory.GetDirectories(Path.Combine(Repo, "src", "Articulate.Web", "Client"), "v*")
                .Where(d => File.Exists(Path.Combine(d, "package.json")))
                .Select(Path.GetFileName)
                .Cast<string>()
                .ToArray();

            Assert.That(lanes, Is.Not.Empty);
            Assert.Multiple(() =>
            {
                foreach (string lane in lanes)
                {
                    var serverRange = props.Descendants("UmbracoCmsPackageVersion")
                        .SingleOrDefault(e => ((string?)e.Attribute("Condition"))?.Contains($"'{lane}'") == true)?.Value;
                    using var package = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo, "src", "Articulate.Web", "Client", lane, "package.json")));
                    var clientRange = package.RootElement.GetProperty("devDependencies").GetProperty("@umbraco-cms/backoffice").GetString()!;

                    Assert.That(serverRange, Is.Not.Null, $"{lane}: no UmbracoCmsPackageVersion in Directory.Packages.props");
                    Assert.That(Regex.Match(clientRange, @"\d+").Value, Is.EqualTo(Regex.Match(serverRange ?? string.Empty, @"\d+").Value), $"{lane}: @umbraco-cms/backoffice {clientRange} vs Umbraco {serverRange}");
                }
            });
        }

        private static string FindRepo()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Directory.Packages.props")))
            {
                dir = dir.Parent;
            }

            return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found above the test directory.");
        }
    }
}
