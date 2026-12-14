using Blogifier.Blogs;
using Blogifier.Identity;
using Blogifier.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Linq;
using System.Threading.Tasks;

namespace Blogifier.Controllers;

[Route("account")]
public class AccountController(
  ILogger<AccountController> logger,
  UserManager userManager,
  SignInManager signInManager,
  BlogManager blogManager,
  IConfiguration configuration) : Controller
{
  protected readonly ILogger _logger = logger;
  protected readonly UserManager _userManager = userManager;
  protected readonly SignInManager _signInManager = signInManager;
  protected readonly BlogManager _blogManager = blogManager;
  private static readonly SemaphoreSlim SetupLock = new(1, 1);
  private readonly string? _setupKey = configuration["Blogifier:SetupKey"];

  [HttpGet]
  [HttpPost]
  public IActionResult Index([FromQuery] AccountModel parameter)
    => RedirectToAction("login", routeValues: parameter);

  [HttpGet("login")]
  public async Task<IActionResult> Login([FromQuery] AccountModel parameter)
  {
    var data = await _blogManager.GetAsync();
    var model = new AccountLoginModel { RedirectUri = parameter.RedirectUri };
    return View($"~/Views/Themes/{data.Theme}/login.cshtml", model);
  }

  [HttpPost("login")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> LoginForm([FromForm] AccountLoginModel model)
  {
    if (ModelState.IsValid)
    {
      var user = await _userManager.FindByEmailAsync(model.Email);
      if (user != null)
      {
        var result = await _signInManager.PasswordSignInAsync(user, model.Password, true, lockoutOnFailure: true);
        if (result.Succeeded)
        {
          _logger.LogInformation("User logged in.");
          if (!Url.IsLocalUrl(model.RedirectUri)) return LocalRedirect("~/");
          return LocalRedirect(model.RedirectUri!);
        }
      }
    }
    model.ShowError = true;
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/login.cshtml", model);
  }

  [HttpGet("register")]
  public async Task<IActionResult> Register([FromQuery] AccountModel parameter)
  {
    var model = new AccountRegisterModel { RedirectUri = parameter.RedirectUri };
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/register.cshtml", model);
  }

  [HttpPost("register")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> RegisterForm([FromForm] AccountRegisterModel model)
  {
    if (ModelState.IsValid)
    {
      var user = new UserInfo(model.UserName)
      {
        NickName = model.NickName,
        Email = model.Email
      };
      var result = await _userManager.CreateAsync(user, model.Password);
      if (result.Succeeded)
      {
        return RedirectToAction("login", routeValues: new AccountModel { RedirectUri = model.RedirectUri });
      }
    }
    model.ShowError = true;
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/register.cshtml", model);
  }

  [HttpGet("logout")]
  public async Task<IActionResult> Logout()
  {
    await _signInManager.SignOutAsync();
    return Redirect("~/");
  }

  [HttpGet("initialize")]
  public async Task<IActionResult> Initialize([FromQuery] AccountModel parameter)
  {
    if (await _blogManager.AnyAsync())
      return RedirectToAction("login", routeValues: parameter);

    if (string.IsNullOrWhiteSpace(_setupKey)) return NotFound();

    var model = new AccountInitializeModel { RedirectUri = parameter.RedirectUri };
    return View($"~/Views/Themes/{BlogifierConstant.DefaultTheme}/initialize.cshtml", model);
  }

  [HttpPost("initialize")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> InitializeForm([FromForm] AccountInitializeModel model)
  {
    if (string.IsNullOrWhiteSpace(_setupKey)) return NotFound();
    if (string.IsNullOrEmpty(model.SetupKey) || model.SetupKey.Length > 128 ||
        !CryptographicOperations.FixedTimeEquals(
          SHA256.HashData(Encoding.UTF8.GetBytes(_setupKey)),
          SHA256.HashData(Encoding.UTF8.GetBytes(model.SetupKey))))
      return NotFound();

    // The launch uses one instance; serialize the first-admin check and creation there.
    await SetupLock.WaitAsync(HttpContext.RequestAborted);
    try
    {
      return await CompleteSetupAsync(model);
    }
    finally
    {
      SetupLock.Release();
    }
  }

  private async Task<IActionResult> CompleteSetupAsync(AccountInitializeModel model)
  {
    ModelState.Remove(nameof(AccountInitializeModel.SetupKey));
    model.SetupKey = null;
    if (await _blogManager.AnyAsync())
      return RedirectToAction("login", routeValues: new AccountModel { RedirectUri = model.RedirectUri });

    if (ModelState.IsValid)
    {
      var user = new UserInfo(model.UserName)
      {
        NickName = model.NickName,
        Email = model.Email,
        Type = UserType.Administrator,
      };
      var result = await _userManager.CreateAsync(user, model.Password);
      if (result.Succeeded)
      {
        var blogData = new BlogData
        {
          Title = model.Title,
          Description = model.Description,
          Theme = BlogifierConstant.DefaultTheme,
          ItemsPerPage = BlogifierConstant.DefaultItemsPerPage,
          Version = BlogifierConstant.DefaultVersion,
          Logo = BlogifierSharedConstant.DefaultLogo
        };
        await _blogManager.SetAsync(blogData);
        return Redirect("~/");
      }
    }
    model.ShowError = true;
    return View($"~/Views/Themes/{BlogifierConstant.DefaultTheme}/initialize.cshtml", model);
  }

  [Authorize]
  [HttpGet("profile")]
  public async Task<IActionResult> Profile([FromQuery] AccountModel parameter)
  {
    var userId = User.FirstUserId();
    var user = await _userManager.FindByIdAsync(userId);
    var model = new AccountProfileEditModel
    {
      RedirectUri = parameter.RedirectUri,
      IsProfile = true,
      Email = user.Email,
      NickName = user.NickName,
      Avatar = user.Avatar,
      Bio = user.Bio,
    };
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/profile.cshtml", model);
  }

  [Authorize]
  [HttpPost("profile")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> ProfileForm([FromForm] AccountProfileEditModel model)
  {
    if (ModelState.IsValid)
    {
      var userId = User.FirstUserId();
      var user = await _userManager.FindByIdAsync(userId);
      user.Email = model.Email;
      user.NickName = model.NickName;
      user.Avatar = model.Avatar;
      user.Bio = model.Bio;
      var result = await _userManager.UpdateAsync(user);
      if (result.Succeeded)
      {
        await _signInManager.SignInAsync(user, isPersistent: true);
      }
      else
      {
        model.Error = result.Errors.FirstOrDefault()?.Description;
      }
    }
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/profile.cshtml", model);
  }

  [Authorize]
  [HttpGet("password")]
  public async Task<IActionResult> Password([FromQuery] AccountModel parameter)
  {
    var model = new AccountProfilePasswordModel
    {
      RedirectUri = parameter.RedirectUri,
      IsPassword = true,
    };
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/password.cshtml", model);
  }

  [Authorize]
  [HttpPost("password")]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Password([FromForm] AccountProfilePasswordModel model)
  {
    if (ModelState.IsValid)
    {
      var userId = User.FirstUserId();
      var user = await _userManager.FindByIdAsync(userId);
      var token = await _userManager.GeneratePasswordResetTokenAsync(user);
      var result = await _userManager.ResetPasswordAsync(user, token, model.Password);
      if (result.Succeeded)
      {
        return await Logout();
      }
      else
      {
        model.Error = result.Errors.FirstOrDefault()?.Description;
      }
    }
    var data = await _blogManager.GetAsync();
    return View($"~/Views/Themes/{data.Theme}/password.cshtml", model);
  }
}
