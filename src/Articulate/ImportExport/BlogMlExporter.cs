#nullable enable
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Argotic.Common;
using Argotic.Syndication.Specialized;
using Articulate.Services;
using Articulate.Syndication.BlogML;
using HtmlAgilityPack;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Media;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Persistence.Querying;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Templates;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.DependencyInjection;

namespace Articulate.ImportExport
{
    /// <summary>
    /// Exporter for blog content to BlogML format.
    /// </summary>
    public class BlogMlExporter(
        IContentService contentService,
        IMediaService mediaService,
        IContentTypeService contentTypeService,
        IDataTypeService dataTypeService,
        ITagService tagService,
        MediaFileManager mediaFileManager,
        ArticulateTempFileSystem articulateTempFileSystem,
        IPublishedUrlProvider urlProvider,
        ISqlContext sqlContext,
        ILogger<BlogMlExporter> logger,
        IArticulateMarkdownConverter articulateMarkdownConverter,
        IJsonSerializer jsonSerializer,
        IImageUrlTokenGenerator imageUrlTokenGenerator)
    {
        [Obsolete("Use the constructor that takes an IJsonSerializer and an IImageUrlTokenGenerator.")]
        public BlogMlExporter(
            IContentService contentService,
            IMediaService mediaService,
            IContentTypeService contentTypeService,
            IDataTypeService dataTypeService,
            ITagService tagService,
            MediaFileManager mediaFileManager,
            ArticulateTempFileSystem articulateTempFileSystem,
            IPublishedUrlProvider urlProvider,
            ISqlContext sqlContext,
            ILogger<BlogMlExporter> logger,
            IArticulateMarkdownConverter articulateMarkdownConverter)
            : this(
                contentService,
                mediaService,
                contentTypeService,
                dataTypeService,
                tagService,
                mediaFileManager,
                articulateTempFileSystem,
                urlProvider,
                sqlContext,
                logger,
                articulateMarkdownConverter,
                StaticServiceProvider.Instance.GetRequiredService<IJsonSerializer>(),
                StaticServiceProvider.Instance.GetRequiredService<IImageUrlTokenGenerator>())
        {
        }

        /// <summary>
        /// Exports the blog content from a root node to a BlogML file.
        /// </summary>
        /// <param name="blogRootNode">The unique identifier of the Articulate root node.</param>
        /// <param name="exportFileName">The name of the file to create.</param>
        /// <param name="exportImagesAsBase64">If true, images are embedded as Base64 strings.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task ExportAsync(
            Guid blogRootNode,
            string exportFileName,
            bool exportImagesAsBase64 = false)
        {
            {
                IContent root = contentService.GetById(blogRootNode) ??
                                throw new InvalidOperationException("No node found with id " + blogRootNode);

                if (!root.ContentType.Alias.InvariantEquals(ArticulateConstants.ContentType.Articulate))
                {
                    throw new InvalidOperationException(
                        $"The node with id {blogRootNode} is not an Articulate root node");
                }

                _ = contentTypeService.Get(ArticulateConstants.ContentType.ArticulateRichText) ??
                    throw new InvalidOperationException(
                        "Articulate is not installed properly, the 'ArticulateRichText' doc type could not be found");
                IDataType categoryDataType = await dataTypeService.GetAsync("Articulate Categories") ??
                                             throw new InvalidOperationException(
                                                 "No Data Type named 'Articulate Categories' found");
                TagConfiguration? categoryConfiguration = categoryDataType.ConfigurationAs<TagConfiguration>();
                var categoryGroup = categoryConfiguration?.Group;
                IDataType tagDataType = await dataTypeService.GetAsync("Articulate Tags") ??
                                        throw new InvalidOperationException(
                                            "No Data Type named 'Articulate Tags' found");
                TagConfiguration? tagConfiguration = tagDataType.ConfigurationAs<TagConfiguration>();
                var tagGroup = tagConfiguration?.Group;

                var blogMlDoc = new BlogMLDocument
                {
                    RootUrl = new Uri(urlProvider.GetUrl(root.Id), UriKind.RelativeOrAbsolute),
                    GeneratedOn = DateTime.UtcNow,
                    Title = new BlogMLTextConstruct(root.GetValue<string>("blogTitle")),
                    Subtitle = new BlogMLTextConstruct(root.GetValue<string>("blogDescription"))
                };

                IContentType authorsContentType =
                    contentTypeService.Get(ArticulateConstants.ContentType.ArticulateAuthors)
                    ?? throw new InvalidOperationException(
                        "Articulate is not installed properly, the 'ArticulateAuthors' doc type could not be found");

                foreach (IContent authorsNode in EnumerateDescendants(
                             root.Id,
                             sqlContext.Query<IContent>().Where(x => x.ContentTypeId == authorsContentType.Id),
                             Ordering.By("CreateDate", Direction.Descending)))
                {
                    AddBlogAuthors(authorsNode, blogMlDoc);
                }

                var usedCategories = new Dictionary<int, ITag>();

                IContentType archiveContentType =
                    contentTypeService.Get(ArticulateConstants.ContentType.ArticulateArchive)
                    ?? throw new InvalidOperationException(
                        "Articulate is not installed properly, the 'ArticulateArchive' doc type could not be found");

                foreach (IContent archiveNode in EnumerateDescendants(
                             root.Id,
                             sqlContext.Query<IContent>().Where(x => x.ContentTypeId == archiveContentType.Id),
                             Ordering.By("CreateDate", Direction.Descending)))
                {
                    AddBlogPosts(archiveNode, blogMlDoc, categoryGroup, tagGroup, exportImagesAsBase64, usedCategories);
                }

                AddBlogCategories(blogMlDoc, usedCategories.Values);

                WriteFile(blogMlDoc, exportFileName);
            }
        }


        private void WriteFile(BlogMLDocument blogMlDoc, string fileName)
        {
            using var stream = new MemoryStream();
            blogMlDoc.Save(stream, new SyndicationResourceSaveSettings { CharacterEncoding = Encoding.UTF8 });
            stream.Position = 0;
            articulateTempFileSystem.AddFile(fileName, stream, true);
        }

        private IEnumerable<IContent> EnumerateDescendants(
            int rootId,
            IQuery<IContent>? filter,
            Ordering? ordering,
            int pageSize = 500)
        {
            var pageIndex = 0;

            while (true)
            {
                IContent[] page = contentService
                    .GetPagedDescendants(rootId, pageIndex++, pageSize, out _, filter, ordering)
                    .ToArray();

                if (page.Length == 0)
                {
                    yield break;
                }

                foreach (IContent item in page)
                {
                    yield return item;
                }

                if (page.Length < pageSize)
                {
                    yield break;
                }
            }
        }

        private static void AddBlogCategories(BlogMLDocument blogMlDoc, IEnumerable<ITag> categories)
        {
            foreach (ITag category in categories)
            {
                var blogMlCategory = new BlogMLCategory
                {
                    Id = category.Id.ToString(),
                    CreatedOn = category.CreateDate,
                    LastModifiedOn = category.UpdateDate,
                    ApprovalStatus = BlogMLApprovalStatus.Approved,
                    ParentId = "0",
                    Title = new BlogMLTextConstruct(category.Text)
                };
                blogMlDoc.Categories.Add(blogMlCategory);
            }
        }

        private void AddBlogAuthors(IContent authorsNode, BlogMLDocument blogMlDoc)
        {
            foreach (IContent author in contentService.EnumeratePagedChildren(authorsNode.Id, 0, int.MaxValue, out _))
            {
                var blogMlAuthor = new BlogMLAuthor
                {
                    Id = author.Key.ToString(),
                    CreatedOn = author.CreateDate,
                    LastModifiedOn = author.UpdateDate,
                    ApprovalStatus = BlogMLApprovalStatus.Approved,
                    Title = new BlogMLTextConstruct(author.Name)
                };
                blogMlDoc.Authors.Add(blogMlAuthor);
            }
        }

        private void AddBlogPosts(
            IContent archiveNode,
            BlogMLDocument blogMlDoc,
            string? categoryGroup,
            string? tagGroup,
            bool exportImagesAsBase64,
            Dictionary<int, ITag> usedCategories)
        {
            const int pageSize = 1000;
            var pageIndex = 0;
            IContent[] posts;
            do
            {
                posts = contentService.EnumeratePagedChildren(
                    archiveNode.Id,
                    pageIndex,
                    pageSize,
                    out _,
                    ordering: Ordering.By("createDate")).ToArray();

                foreach (IContent child in posts)
                {
                    if (!child.Published)
                    {
                        continue;
                    }

                    ProcessSinglePost(child, blogMlDoc, categoryGroup, tagGroup, exportImagesAsBase64, usedCategories);
                }

                pageIndex++;
            }
            while (posts.Length == pageSize);
        }

        private void ProcessSinglePost(
            IContent child,
            BlogMLDocument blogMlDoc,
            string? categoryGroup,
            string? tagGroup,
            bool exportImagesAsBase64,
            Dictionary<int, ITag> usedCategories)
        {
            var content = GetPostContent(child);
            var postUrl = new Uri(urlProvider.GetUrl(child.Id), UriKind.RelativeOrAbsolute);
            var postAbsoluteUrl = new Uri(urlProvider.GetUrl(child.Id, UrlMode.Absolute), UriKind.Absolute);

            BlogMLPost blogMlPost = CreateBlogMlPost(child, content, postUrl);

            AssignAuthorToPost(blogMlPost, blogMlDoc, GetPublishedValue<string>(child, "author"));
            AssignCategoriesToPost(blogMlPost, child, categoryGroup, usedCategories);
            AssignTagsToPost(blogMlPost, child, tagGroup);
            AttachPostImage(blogMlPost, child, postAbsoluteUrl, exportImagesAsBase64);

            _ = blogMlDoc.AddPost(blogMlPost);
        }

        private string GetPostContent(IContent child)
        {
            if (child.ContentType.Alias.InvariantEquals(ArticulateConstants.ContentType.ArticulateRichText))
            {
                // Block placeholders are dropped. Block expansion is editor-specific
                // and should be added only when BlogML can represent those structures explicitly.
                return GetRichTextHtml(
                    GetPublishedValue<string>(child, "richText"),
                    jsonSerializer,
                    urlProvider,
                    imageUrlTokenGenerator,
                    logger);
            }

            if (child.ContentType.Alias.InvariantEquals(ArticulateConstants.ContentType.ArticulateMarkdown))
            {
                // Markdown exports as sanitized HTML because BlogML content is HTML-oriented.
                // MDX/component syntax is intentionally unsupported by the current Markdown converter.
                var markdown = GetPublishedValue<string>(child, "markdown");
                return markdown is not null ? articulateMarkdownConverter.ToHtml(markdown) : string.Empty;
            }

            return string.Empty;
        }

        /// <summary>
        /// Gets the markup of a stored rich text value with page, media and image links resolved to absolute URLs.
        /// </summary>
        /// <remarks>
        /// The editor stores JSON (<c>{"markup", "blocks"}</c>) with links as <c>{localLink:guid}</c> and image paths
        /// removed; legacy plain HTML parses as markup. URLs are absolute because relative links mean nothing outside this site,
        /// and the editor-only attributes and block placeholders are removed.
        /// </remarks>
        internal static string GetRichTextHtml(
            string? storedValue,
            IJsonSerializer jsonSerializer,
            IPublishedUrlProvider urlProvider,
            IImageUrlTokenGenerator imageUrlTokenGenerator,
            ILogger logger)
        {
            var markup = !string.IsNullOrWhiteSpace(storedValue)
                && RichTextPropertyEditorHelper.TryParseRichTextEditorValue(storedValue, jsonSerializer, logger, out RichTextEditorValue? richText)
                    ? richText.Markup
                    : null;
            if (string.IsNullOrWhiteSpace(markup))
            {
                return string.Empty;
            }

            markup = new HtmlLocalLinkParser(urlProvider).EnsureInternalLinks(markup, UrlMode.Absolute);
            markup = new HtmlImageSourceParser(key => urlProvider.GetMediaUrl(key, UrlMode.Absolute), imageUrlTokenGenerator)
                .EnsureImageSources(markup);
            return RemoveEditorMarkup(markup);
        }

        // Same attributes RteBlockRenderingValueConverter removes (numeric img rel, data-udi on links and images),
        // plus block placeholders, which hold keys of blocks that only exist on this site.
        private static string RemoveEditorMarkup(string html)
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            if (doc.ParseErrors.Any())
            {
                return html;
            }

            var modified = false;
            foreach (HtmlNode img in doc.DocumentNode.SelectNodes("//img[@rel]") ?? Enumerable.Empty<HtmlNode>())
            {
                if (int.TryParse(img.GetAttributeValue("rel", string.Empty), NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    img.Attributes.Remove("rel");
                    modified = true;
                }
            }

            foreach (HtmlNode node in doc.DocumentNode.SelectNodes("(//a|//img)[@data-udi]") ?? Enumerable.Empty<HtmlNode>())
            {
                node.Attributes.Remove("data-udi");
                modified = true;
            }

            foreach (HtmlNode block in doc.DocumentNode.SelectNodes("//umb-rte-block|//umb-rte-block-inline") ?? Enumerable.Empty<HtmlNode>())
            {
                block.Remove();
                modified = true;
            }

            return modified ? doc.DocumentNode.OuterHtml : html;
        }

        private static BlogMLPost CreateBlogMlPost(IContent child, string content, Uri postUrl)
        {
            return new BlogMLPost
            {
                Id = child.Key.ToString(),
                Name = new BlogMLTextConstruct(GetPublishedName(child)),
                Title = new BlogMLTextConstruct(GetPublishedName(child)),
                ApprovalStatus = BlogMLApprovalStatus.Approved,
                PostType = BlogMLPostType.Normal,
                CreatedOn = GetPostDate(child),
                LastModifiedOn = child.UpdateDate,
                Content = new BlogMLTextConstruct(content, BlogMLContentType.Html),
                Excerpt = new BlogMLTextConstruct(GetPublishedValue<string>(child, "excerpt")),
                Url = postUrl
            };
        }

        /// <summary>
        /// Gets the post's publish date, falling back to the node's create date when it is not set.
        /// </summary>
        /// <remarks>
        /// The importer writes BlogML <c>date-created</c> into <c>publishedDate</c>, so exporting the node's
        /// create date would replace the post date with the import date on every export/import round trip.
        /// </remarks>
        internal static DateTime GetPostDate(IContent post)
        {
            DateTime publishedDate = GetPublishedValue<DateTime>(post, "publishedDate");
            return publishedDate == default ? post.CreateDate : publishedDate;
        }

        // Only published posts are exported, so every value read for a post must be the
        // published one: GetValue without `published: true` returns the edited value,
        // which would leak saved-but-unpublished changes into the export.
        private static TValue GetPublishedValue<TValue>(IContent content, string propertyTypeAlias) =>
            content.GetValue<TValue>(propertyTypeAlias, null, null, published: true);

        private static string GetPublishedName(IContent content) =>
            string.IsNullOrWhiteSpace(content.PublishName) ? content.Name : content.PublishName;

        private static void AssignAuthorToPost(BlogMLPost blogMlPost, BlogMLDocument blogMlDoc, string? authorName)
        {
            BlogMLAuthor? author = blogMlDoc.Authors?.FirstOrDefault(x =>
                x.Title is not null && x.Title.Content.InvariantEquals(authorName));

            if (author is not null)
            {
                blogMlPost.Authors.Add(author.Id);
            }
        }

        private void AssignCategoriesToPost(
            BlogMLPost blogMlPost,
            IContent child,
            string? categoryGroup,
            Dictionary<int, ITag> usedCategories)
        {
            IEnumerable<ITag> categories = tagService.GetTagsForEntity(child.Id, categoryGroup);
            foreach (ITag category in categories)
            {
                blogMlPost.Categories.Add(category.Id.ToString());
                _ = usedCategories.TryAdd(category.Id, category);
            }
        }

        private void AssignTagsToPost(BlogMLPost blogMlPost, IContent child, string? tagGroup)
        {
            var tags = tagService.GetTagsForEntity(child.Id, tagGroup).Select(t => t.Text).ToList();
            if (tags.Count > 0)
            {
                _ = blogMlPost.AddExtension(new TagsSyndicationExtension
                {
                    Context = { Tags = new Collection<string>(tags) }
                });
            }
        }

        private void AttachPostImage(
            BlogMLPost blogMlPost,
            IContent child,
            Uri postAbsoluteUrl,
            bool exportImagesAsBase64)
        {
            _ = TryExtractImage(exportImagesAsBase64, child, postAbsoluteUrl, blogMlPost);
        }

        private bool TryExtractImage(
            bool exportImagesAsBase64,
            IContent child,
            Uri postAbsoluteUrl,
            BlogMLPost blogMlPost)
        {
            if (!TryGetMediaId(child, out Guid mediaId))
            {
                return false;
            }

            IMedia? media = mediaService.GetById(mediaId);
            if (media is null)
            {
                logger.LogWarning(
                    "Post '{PostName}' (Id: {PostId}) references Media {MediaId} which could not be found in the database.",
                    child.Name,
                    child.Id,
                    mediaId);
                return false;
            }

            if (!TryGetMediaPath(media, out string? mediaPath))
            {
                logger.LogWarning(
                    "Post '{PostName}' (Id: {PostId}) references Media {MediaId} ('{MediaName}') but its file path could not be resolved.",
                    child.Name,
                    child.Id,
                    mediaId,
                    media.Name);
                return false;
            }

            var mime = mediaPath!.GetImageMimeType();
            if (string.IsNullOrWhiteSpace(mime))
            {
                logger.LogWarning(
                    "Post '{PostName}' (Id: {PostId}) references Media {MediaId} ('{MediaName}') at path '{MediaPath}' but MIME type could not be determined.",
                    child.Name,
                    child.Id,
                    mediaId,
                    media.Name,
                    mediaPath);
                return false;
            }

            try
            {
                BlogMLAttachment attachment =
                    CreateAttachmentFromMedia(exportImagesAsBase64, media, mediaPath!, mime, postAbsoluteUrl);
                blogMlPost.Attachments.Add(attachment);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Could not add the file to the blogML post attachments for Post '{PostName}' (Id: {PostId}).",
                    child.Name,
                    child.Id);
                return false;
            }
        }

        // Handles both V1 and V3 media formats
        private bool TryGetMediaId(IContent content, out Guid mediaId)
        {
            mediaId = Guid.Empty;
            if (!content.HasProperty("postImage"))
            {
                return false;
            }

            var value = GetPublishedValue<string>(content, "postImage");
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            if (value.DetectIsJson())
            {
                try
                {
                    using var doc = JsonDocument.Parse(value);
                    JsonElement firstElement = doc.RootElement.EnumerateArray().FirstOrDefault();
                    if (firstElement.ValueKind != JsonValueKind.Undefined
                        && firstElement.TryGetProperty("mediaKey", out JsonElement mediaKeyElement)
                        && Guid.TryParse(mediaKeyElement.GetString(), out mediaId))
                    {
                        return true;
                    }
                }
                catch (JsonException)
                {
                    // Ignore and fall through to try other formats
                    logger.LogDebug("Failed to parse JSON for media value '{MediaValue}', falling back to UDI.", value);
                }
            }

            if (UdiParser.TryParse(value, out Udi? udi) && udi is GuidUdi guidUdi)
            {
                mediaId = guidUdi.Guid;
                return true;
            }

            return false;
        }

        // Handles both V1 and V3 media formats
        private bool TryGetMediaPath(IMedia media, out string? mediaPath)
        {
            var rawValue = media.GetValue<string>(Constants.Conventions.Media.File);
            if (rawValue is null)
            {
                mediaPath = null;
                return false;
            }

            if (rawValue.DetectIsJson())
            {
                try
                {
                    using var doc = JsonDocument.Parse(rawValue);
                    if (doc.RootElement.TryGetProperty("src", out JsonElement src))
                    {
                        mediaPath = src.GetString();
                        return !string.IsNullOrWhiteSpace(mediaPath);
                    }
                }
                catch (JsonException)
                {
                    // Ignore, fall back to standard path handling
                    logger.LogDebug("Failed to parse JSON for media value '{MediaValue}', falling back to standard path handling.", rawValue);
                }
            }

            mediaPath = mediaFileManager.GetMediaPath(
                rawValue,
                media.Key,
                media.Properties[Constants.Conventions.Media.File]!.PropertyType.Key);

            return !string.IsNullOrWhiteSpace(mediaPath);
        }

        private BlogMLAttachment CreateAttachmentFromMedia(
            bool exportImagesAsBase64,
            IMedia media,
            string mediaFilePath,
            string mimeType,
            Uri postAbsoluteUrl)
        {
            var imageUrl =
                new Uri(
                    postAbsoluteUrl.GetLeftPart(UriPartial.Authority) + mediaFilePath.EnsureStartsWith('/'),
                    UriKind.Absolute);
            var attachment = new BlogMLAttachment
            {
                Url = imageUrl, ExternalUri = imageUrl, IsEmbedded = exportImagesAsBase64, MimeType = mimeType
            };

            if (exportImagesAsBase64)
            {
                using Stream mediaFileStream = mediaFileManager.GetFile(media, out _);
                using var memoryStream = new MemoryStream();
                mediaFileStream.CopyTo(memoryStream);
                attachment.Content = Convert.ToBase64String(memoryStream.ToArray());
            }
            else
            {
                attachment.Content = string.Empty;
            }

            return attachment;
        }
    }
}
