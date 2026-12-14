using Blogifier.Blogs;
using Blogifier.Posts;
using Blogifier.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace Blogifier.Controllers;

[Route("page")]
public class PageController(
  ILogger<PageController> logger,
  MainMamager mainMamager,
  PostManager postManager) : Controller
{
  protected readonly ILogger _logger = logger;
  protected readonly MainMamager _mainMamager = mainMamager;
  protected readonly PostManager _postManager = postManager;

  [HttpGet("{slug}")]
  public async Task<IActionResult> GetAsync([FromRoute] string slug)
  {
    var main = await _mainMamager.GetAsync();
    var postSlug = await _postManager.GetToHtmlAsync(slug);
    if (postSlug.Post.State < PostState.Release)
    {
      if (User.Identity?.IsAuthenticated != true || User.FirstUserId() != postSlug.Post.User.Id)
        return Redirect("~/404");
    }
    else if (postSlug.Post.PostType != PostType.Page)
    {
      return Redirect($"~/post/{postSlug.Post.Slug}");
    }
    var categoriesUrl = Url.Content("~/category");
    var model = new PostModel(postSlug, categoriesUrl, main);
    return View($"~/Views/Themes/{main.Theme}/post.cshtml", model);
  }
}
