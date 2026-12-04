#if UMBRACO_19_OR_GREATER
using Lucene.Net.Analysis.Standard;
using Lucene.Net.QueryParsers.Classic;
using Lucene.Net.Search;
using Lucene.Net.Util;
using NUnit.Framework;

namespace Articulate.Tests.Services
{
    [TestFixture]
    public class DefaultArticulateSearcherTests
    {
        // The provider's default tier boosts.
        private static readonly (string, float)[] Tiers = [("texts", 1f), ("textsr1", 6f), ("textsr2", 4f), ("textsr3", 2f)];

        [Test]
        public void BuildQuery_Matches_Any_Word_With_Legacy_Field_Weights_Times_Tier_Boosts()
        {
            var query = DefaultArticulateSearcher.BuildQuery("umbraco blog", Tiers);

            Assert.Multiple(() =>
            {
                Assert.That(query, Does.StartWith("+("));
                Assert.That(query, Does.Contain("Field_Umb_Name_textsr1:\"umbraco blog\"^90 "));
                Assert.That(query, Does.Contain("Field_umbracoUrlName_texts:blog^6 Field_umbracoUrlName_texts:blog*^1 "));
                Assert.That(query, Does.Contain("Field_markdown_textsr2:umbraco^16 Field_markdown_textsr2:umbraco*^4 "));
                Assert.That(query, Does.Contain("Field_excerpt_textsr3:\"umbraco blog\"^20 "));
                Assert.That(query, Does.Contain("Field_categories_texts:\"umbraco blog\"^5 "));
                Assert.That(query, Does.Not.Contain("Field_Umb_Name_texts:"), "the name is only indexed in R1");
                Assert.That(query, Does.Not.Contain("Field_tags_textsr1:"), "tags are only indexed as plain text");
            });

            // Words are optional clauses inside one required group, so any word can match.
            var parsed = (BooleanQuery)Parse(query);
            Assert.That(parsed.Clauses, Has.Count.EqualTo(1));
            Assert.That(parsed.Clauses[0].Occur, Is.EqualTo(Occur.MUST));
            var anyWord = (BooleanQuery)parsed.Clauses[0].Query;
            Assert.That(anyWord.Clauses.All(c => c.Occur == Occur.SHOULD), Is.True);

            // 14 filled field tiers x (phrase + 2 words x (exact + prefix)).
            Assert.That(anyWord.Clauses, Has.Count.EqualTo(14 * 5));
        }

        [Test]
        public void BuildQuery_Skips_The_Phrase_For_One_Word()
        {
            var query = DefaultArticulateSearcher.BuildQuery("umbraco", Tiers);

            Assert.That(query, Does.Not.Contain("\""));
            Assert.That(((BooleanQuery)((BooleanQuery)Parse(query)).Clauses[0].Query).Clauses, Has.Count.EqualTo(14 * 2));
        }

        [Test]
        public void BuildQuery_Escapes_Syntax_And_Caps_Words()
        {
            var query = DefaultArticulateSearcher.BuildQuery("c++ \"quoted\" a:b " + string.Join(' ', Enumerable.Range(1, 20).Select(i => $"w{i}")), Tiers);

            Assert.That(query, Does.Contain(@"Field_markdown_texts:c\+\+^4 "));
            Assert.That(query, Does.Contain(@"Field_markdown_texts:a\:b^4 "));
            Assert.That(query, Does.Contain("Field_markdown_texts:w7^4 "));
            Assert.That(query, Does.Not.Contain("w8"), "the phrase is capped with the words");
            Assert.That(query, Does.Contain(@"Field_markdown_texts:""c\+\+ \""quoted\"" a\:b w1 w2 w3 w4 w5 w6 w7""^10 "));
            Assert.DoesNotThrow(() => Parse(query));
        }

        [Test]
        [SetCulture("de-DE")]
        public void BuildQuery_Formats_Configured_Boosts_Invariantly()
        {
            var query = DefaultArticulateSearcher.BuildQuery("blog", [("textsr1", 1.5f)]);

            Assert.That(query, Does.Contain("Field_markdown_textsr1:blog*^1.5 "));
            Assert.DoesNotThrow(() => Parse(query));
        }

        private static Query Parse(string query)
            => new QueryParser(LuceneVersion.LUCENE_48, "x", new StandardAnalyzer(LuceneVersion.LUCENE_48)).Parse(query);
    }
}
#endif
