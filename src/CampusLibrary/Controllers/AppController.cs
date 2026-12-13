using CampusLibrary.Helpers;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusLibrary.Controllers;

/// <summary>Base class: current user helpers, flash messages (TempData) and safe "go back" redirects.</summary>
public abstract class AppController : Controller
{
    protected int UserId => User.GetUserId();
    protected bool IsLibrarian => User.IsLibrarian();

    /// <summary>One-shot message shown at the top of the next page (type: success, error or info).</summary>
    protected void Flash(string type, string message)
    {
        TempData["FlashType"] = type;
        TempData["FlashMessage"] = message;
    }

    protected void Flash(ServiceResult result) => Flash(result.Ok ? "success" : "error", result.Message);

    /// <summary>Redirects to <paramref name="back"/> when it is a local URL (no open redirect), otherwise to the fallback.</summary>
    protected IActionResult Back(string? back, string fallback) =>
        LocalRedirect(!string.IsNullOrEmpty(back) && Url.IsLocalUrl(back) ? back : fallback);
}
