using Blogifier.Blogs;
using Blogifier.Identity;
using Blogifier.Newsletters;
using Blogifier.Shared;
using Blogifier.Storages;
using System.Linq;

namespace Blogifier;

internal static class BlogMappings
{

  public static IQueryable<PostDto> SelectPost(this IQueryable<Post> query) =>
    query.Select(p => new PostDto
    {
      Id = p.Id,
      User = new UserDto { Id = p.User.Id, Email = p.User.Email!, NickName = p.User.NickName, Avatar = p.User.Avatar, Bio = p.User.Bio },
      Title = p.Title,
      Slug = p.Slug,
      Description = p.Description,
      Content = p.Content,
      Cover = p.Cover,
      Views = p.Views,
      PublishedAt = p.PublishedAt,
      PostType = p.PostType,
      State = p.State,
      Categories = p.PostCategories!.Select(c => new CategoryDto { Id = c.Category.Id, Content = c.Category.Content }).ToList(),
    });

  public static IQueryable<PostItemDto> SelectPostItem(this IQueryable<Post> query) =>
    query.Select(p => new PostItemDto
    {
      Id = p.Id,
      User = new UserDto { Id = p.User.Id, Email = p.User.Email!, NickName = p.User.NickName, Avatar = p.User.Avatar, Bio = p.User.Bio },
      Title = p.Title,
      Slug = p.Slug,
      Description = p.Description,
      Cover = p.Cover,
      State = p.State,
      PublishedAt = p.PublishedAt,
      Categories = p.PostCategories!.Select(c => new CategoryDto { Id = c.Category.Id, Content = c.Category.Content }).ToList(),
    });

  public static IQueryable<PostToHtmlDto> SelectPostToHtml(this IQueryable<Post> query) =>
    query.Select(p => new PostToHtmlDto
    {
      Id = p.Id,
      User = new UserDto { Id = p.User.Id, Email = p.User.Email!, NickName = p.User.NickName, Avatar = p.User.Avatar, Bio = p.User.Bio },
      Title = p.Title,
      Slug = p.Slug,
      Description = p.Description,
      Content = p.Content,
      Cover = p.Cover,
      Views = p.Views,
      PublishedAt = p.PublishedAt,
      PostType = p.PostType,
      State = p.State,
      Categories = p.PostCategories!.Select(c => new CategoryDto { Id = c.Category.Id, Content = c.Category.Content }).ToList(),
    });

  public static IQueryable<PostEditorDto> SelectPostEditor(this IQueryable<Post> query) =>
    query.Select(p => new PostEditorDto
    {
      Id = p.Id,
      Title = p.Title,
      Slug = p.Slug,
      Description = p.Description,
      Content = p.Content,
      Cover = p.Cover,
      PublishedAt = p.PublishedAt,
      PostType = p.PostType,
      State = p.State,
      Categories = p.PostCategories!.Select(c => new CategoryDto { Id = c.Category.Id, Content = c.Category.Content }).ToList(),
    });

  public static IQueryable<UserDto> SelectUser(this IQueryable<UserInfo> query) =>
    query.Select(p => new UserDto
    {
      Id = p.Id,
      Email = p.Email!,
      NickName = p.NickName,
      Avatar = p.Avatar,
      Bio = p.Bio,
    });

  public static IQueryable<UserInfoDto> SelectUserInfo(this IQueryable<UserInfo> query) =>
    query.Select(p => new UserInfoDto
    {
      Id = p.Id,
      Email = p.Email!,
      UserName = p.UserName!,
      NickName = p.NickName,
      Avatar = p.Avatar,
      Bio = p.Bio,
      Type = p.Type,
    });

  public static IQueryable<StorageDto> SelectStorage(this IQueryable<Storage> query) =>
    query.Select(p => new StorageDto
    {
      Id = p.Id,
      Slug = p.Slug,
      Name = p.Name,
      Length = p.Length,
      ContentType = p.ContentType,
    });

  public static IQueryable<SubscriberDto> SelectSubscriber(this IQueryable<Subscriber> query) =>
    query.Select(p => new SubscriberDto
    {
      Id = p.Id,
      CreatedAt = p.CreatedAt,
      Email = p.Email,
      Ip = p.Ip,
      Country = p.Country,
      Region = p.Region,
    });

  public static IQueryable<NewsletterDto> SelectNewsletter(this IQueryable<Newsletter> query) =>
    query.Select(p => new NewsletterDto
    {
      Id = p.Id,
      CreatedAt = p.CreatedAt,
      PostId = p.PostId,
      Post = new PostBriefDto { Id = p.Post.Id, Title = p.Post.Title, Slug = p.Post.Slug },
      Success = p.Success,
    });

  public static StorageDto ToStorageDto(this Storage p) =>
    new()
    {
      Id = p.Id,
      Slug = p.Slug,
      Name = p.Name,
      Length = p.Length,
      ContentType = p.ContentType,
    };

  public static MainDto ToMainDto(this BlogData p) =>
    new()
    {
      Title = p.Title,
      Description = p.Description,
      Logo = p.Logo,
      Theme = p.Theme,
      HeaderScript = p.HeaderScript,
      FooterScript = p.FooterScript,
      Version = p.Version,
      ItemsPerPage = p.ItemsPerPage,
    };

  public static BlogEitorDto ToBlogEditorDto(this BlogData p) =>
    new()
    {
      Title = p.Title,
      Description = p.Description,
      HeaderScript = p.HeaderScript,
      FooterScript = p.FooterScript,
      ItemsPerPage = p.ItemsPerPage,
      IncludeFeatured = p.IncludeFeatured,
    };

  public static MailSettingDto ToMailSettingDto(this MailSettingData p) =>
    new()
    {
      Enabled = p.Enabled,
      Host = p.Host,
      Port = p.Port,
      UserEmail = p.UserEmail,
      UserPassword = p.UserPassword,
      FromName = p.FromName,
      FromEmail = p.FromEmail,
      ToName = p.ToName,
    };

  public static MailSettingData ToMailSettingData(this MailSettingDto p) =>
    new()
    {
      Enabled = p.Enabled,
      Host = p.Host,
      Port = p.Port,
      UserEmail = p.UserEmail,
      UserPassword = p.UserPassword,
      FromName = p.FromName,
      FromEmail = p.FromEmail,
      ToName = p.ToName,
    };

  public static Subscriber ToSubscriber(this SubscriberApplyDto p) =>
    new()
    {
      Email = p.Email,
    };

  public static PostEditorDto ToPostEditorDto(this Post p) =>
    new()
    {
      Id = p.Id,
      Title = p.Title,
      Slug = p.Slug,
      Description = p.Description,
      Content = p.Content,
      Cover = p.Cover,
      PublishedAt = p.PublishedAt,
      PostType = p.PostType,
      State = p.State,
      Categories = p.PostCategories?.Select(c => new CategoryDto { Id = c.Category.Id, Content = c.Category.Content }).ToList() ?? new(),
    };
}
