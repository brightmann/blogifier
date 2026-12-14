using Blogifier.Posts;
using Blogifier.Shared;
using Blogifier.Storages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Blogifier.Interfaces;

[ApiController]
[Authorize(Policy = BlogifierConstant.AdminPolicy)]
[Route("api/post")]
public class PostController(PostProvider postProvider, IConfiguration configuration) : ControllerBase
{
  private readonly PostProvider _postProvider = postProvider;
  private bool ImageLinksOnly => configuration.GetValue<bool>("Blogifier:ImageLinksOnly");

  private static bool InvalidLinkedMedia(PostEditorDto post) =>
    (!string.IsNullOrWhiteSpace(post.Cover) && post.Cover != BlogifierSharedConstant.DefaultCover &&
     (!Uri.TryCreate(post.Cover, UriKind.Absolute, out var cover) || cover.Scheme != "https")) ||
    new[] { post.Content, post.Description }.Any(text => text != null &&
      (text.Contains("data:image", StringComparison.OrdinalIgnoreCase) || text.Contains("blob:", StringComparison.OrdinalIgnoreCase)));

  [HttpGet("items/{filter}/{postType}")]
  public async Task<IEnumerable<PostItemDto>> GetItemsAsync([FromRoute] PublishedStatus filter, [FromRoute] PostType postType) =>
    await _postProvider.GetAsync(filter, postType);

  [HttpGet("items/search/{term}")]
  public async Task<IEnumerable<PostItemDto>> GetSearchAsync([FromRoute] string term) =>
    await _postProvider.GetSearchAsync(term);

  [HttpGet("byslug/{slug}")]
  public async Task<PostEditorDto> GetPostBySlug(string slug) => await _postProvider.GetEditorAsync(slug);

  [HttpPost("add")]
  [RequestSizeLimit(128 * 1024 * 1024)]
  public async Task<ActionResult<string>> AddPostAsync([FromServices] StorageManager storageManager, [FromBody] PostEditorDto post)
  {
    if (ImageLinksOnly && InvalidLinkedMedia(post))
      return BadRequest("Only external HTTPS image links are supported.");
    var userId = User.FirstUserId();
    var uploadAt = DateTime.UtcNow;
    if (!ImageLinksOnly && !string.IsNullOrEmpty(post.Cover))
    {
      var coverUrl = await storageManager.UploadImagesBase64(uploadAt, userId, post.Cover);
      post.Cover = coverUrl;
    }
    if (!ImageLinksOnly)
      post.Content = await storageManager.UploadImagesBase64FoHtml(uploadAt, userId, post.Content);
    return await _postProvider.AddAsync(post, userId);
  }

  [HttpPut("update")]
  [RequestSizeLimit(128 * 1024 * 1024)]
  public async Task<IActionResult> UpdateAsync([FromServices] StorageManager storageManager, [FromBody] PostEditorDto post)
  {
    if (ImageLinksOnly && InvalidLinkedMedia(post))
      return BadRequest("Only external HTTPS image links are supported.");
    var userId = User.FirstUserId();
    var uploadAt = DateTime.UtcNow;
    if (!ImageLinksOnly && !string.IsNullOrEmpty(post.Cover))
    {
      var coverUrl = await storageManager.UploadImagesBase64(uploadAt, userId, post.Cover);
      post.Cover = coverUrl;
    }
    if (!ImageLinksOnly)
      post.Content = await storageManager.UploadImagesBase64FoHtml(uploadAt, userId, post.Content);
    await _postProvider.UpdateAsync(post, userId);
    return NoContent();
  }

  [HttpPut("state/{id:int}")]
  public async Task StateAsynct([FromRoute] int id, [FromBody] PostState state)
  {
    await _postProvider.StateAsynct(id, state);
  }

  [HttpPut("state/{idsString}")]
  public async Task StateAsynct([FromRoute] string idsString, [FromBody] PostState state)
  {
    var ids = idsString.Split(',').Select(int.Parse);
    await _postProvider.StateAsynct(ids, state);
  }

  [HttpDelete("{id:int}")]
  public async Task DeleteAsync([FromRoute] int id)
  {
    await _postProvider.DeleteAsync(id);
  }

  [HttpDelete("{idsString}")]
  public async Task DeleteAsync([FromRoute] string idsString)
  {
    var ids = idsString.Split(',').Select(int.Parse);
    await _postProvider.DeleteAsync(ids);
  }
}
