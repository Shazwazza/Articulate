#nullable enable
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Moq;
using NUnit.Framework;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;

namespace Articulate.Tests.Models
{
    [TestFixture]
    public class SocialMetaTagsTests
    {
        [Test]
        public void Front_page_describes_the_blog_instead_of_the_archive()
        {
            var model = new TestListModel("Articles", banner: "/media/banner.jpg?width=1024&hmac=abc")
            {
                SocialTitle = "My Blog",
                SocialUrl = "https://example.com/"
            };

            Dictionary<string, string> tags = Render(model);

            Assert.Multiple(() =>
            {
                Assert.That(tags["og:title"], Is.EqualTo("My Blog"));
                Assert.That(tags["og:type"], Is.EqualTo("website"));
                Assert.That(tags["og:url"], Is.EqualTo("https://example.com/"));
                Assert.That(tags["og:image"], Is.EqualTo("https://example.com/media/banner.jpg?width=1024&hmac=abc"));
                Assert.That(tags["og:description"], Is.EqualTo("About my blog"));
                Assert.That(model.Name, Is.EqualTo("Articles"), "Themes still see the archive name.");
            });
        }

        [TestCase("Social text", "Social text")]
        [TestCase("", "Excerpt text")]
        public void Post_is_an_article_with_its_own_image_and_description(string socialDescription, string expectedDescription)
        {
            IPublishedContent media = UmbracoStaticServices.CreateContent(
                200, "Image", "Image", ("umbracoFile", "/media/post.jpg"));
            var crops = new ImageCropperValue
            {
                Src = "/media/post.jpg",
                Crops = [new ImageCropperValue.ImageCropperCrop { Alias = "wide", Width = 1024, Height = 512 }]
            };
            IPublishedContent content = UmbracoStaticServices.CreateContent(
                100,
                "My post",
                ArticulateConstants.ContentType.ArticulateMarkdown,
                ("excerpt", "Excerpt text"),
                ("socialDescription", socialDescription),
                ("postImage", new MediaWithCrops(media, Mock.Of<IPublishedValueFallback>(), crops)));

            Dictionary<string, string> tags = Render(new PostModel(content, Mock.Of<IPublishedValueFallback>()));

            Assert.Multiple(() =>
            {
                Assert.That(tags["og:title"], Is.EqualTo("My post"));
                Assert.That(tags["og:type"], Is.EqualTo("article"));
                Assert.That(tags["og:url"], Is.EqualTo("https://example.com/blog/"));
                Assert.That(tags["og:image"], Is.EqualTo(UmbracoStaticServices.ImageUrl));
                Assert.That(tags["og:description"], Is.EqualTo(expectedDescription));
            });
        }

        [TestCase("/media/author.jpg", "https://example.com/media/author.jpg")]
        [TestCase("", "https://example.com/media/banner.jpg")]
        public void Author_image_is_preferred_over_the_blog_banner(string authorImage, string expectedImage)
        {
            var model = new TestAuthorModel(authorImage) { SocialUrl = "https://example.com/authors/jane/" };

            Assert.That(Render(model)["og:image"], Is.EqualTo(expectedImage));
        }

        [TestCase("http://", "example.com")]
        [TestCase("/media/banner.jpg", "")]
        public void Image_without_a_usable_url_is_left_out(string banner, string host)
        {
            var model = new TestListModel("Articles", banner) { SocialUrl = "https://example.com/" };

            Assert.That(Render(model, host).Keys, Does.Not.Contain("og:image"));
        }

        [Test]
        public void Image_on_external_storage_keeps_its_own_domain()
        {
            var model = new TestListModel("Articles", banner: "https://cdn.example.net/banner.jpg") { SocialUrl = "https://example.com/" };

            Assert.That(Render(model)["og:image"], Is.EqualTo("https://cdn.example.net/banner.jpg"));
        }

        [Test]
        public void Missing_banner_and_description_render_no_empty_tags()
        {
            var model = new TestListModel("Articles", description: string.Empty) { SocialUrl = "https://example.com/" };

            Assert.That(Render(model).Keys, Is.EquivalentTo(new[] { "og:title", "og:type", "og:url" }));
        }

        private static Dictionary<string, string> Render(IMasterModel model, string host = "example.com")
        {
            DefaultHttpContext httpContext = new();
            httpContext.Request.Scheme = "https";
            httpContext.Request.Host = new HostString(host);
            IHtmlHelper html = Mock.Of<IHtmlHelper>(x => x.ViewContext == new ViewContext { HttpContext = httpContext });

            using var writer = new StringWriter();
            html.SocialMetaTags(model).WriteTo(writer, HtmlEncoder.Default);

            return Regex.Matches(writer.ToString(), "<meta content=\"(?<content>[^\"]*)\" property=\"(?<property>[^\"]*)\" />")
                .ToDictionary(x => x.Groups["property"].Value, x => WebUtility.HtmlDecode(x.Groups["content"].Value));
        }

        // Sets the blog values that would otherwise be read from published content.
        private class TestListModel : ListModel
        {
            public TestListModel(string contentName, string banner = "", string description = "About my blog")
                : base(
                    UmbracoStaticServices.CreateContent(100, contentName, ArticulateConstants.ContentType.Articulate),
                    new PagerModel(10, 0, 1),
                    [],
                    Mock.Of<IPublishedValueFallback>())
            {
                BlogBanner = banner;
                BlogDescription = description;
            }
        }

        private sealed class TestAuthorModel(string image) : TestListModel("Jane", "/media/banner.jpg"), IImageModel
        {
            public string CroppedWideUrl => image;

            MediaWithCrops? IImageModel.Image => null;

            string IImageModel.Url => string.Empty;
        }
    }
}
