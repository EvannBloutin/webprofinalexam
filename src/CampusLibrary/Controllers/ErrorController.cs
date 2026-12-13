using CampusLibrary.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusLibrary.Controllers;

/// <summary>Friendly error pages (403, 404, 500...). Re-executed by the status code middleware.</summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ErrorController : Controller
{
    [Route("error/{code:int}")]
    public IActionResult Index(int code)
    {
        var vm = code switch
        {
            403 => new ErrorVm { Code = 403, Title = "Not allowed", Message = "This page is reserved for librarians." },
            404 => new ErrorVm { Code = 404, Title = "Page not found", Message = "The page you are looking for does not exist, or it was removed." },
            400 => new ErrorVm { Code = 400, Title = "Request refused", Message = "The request could not be verified. Go back, reload the page and try again." },
            _ => new ErrorVm { Code = 500, Title = "Something went wrong", Message = "An unexpected error occurred. Please try again in a moment." }
        };
        Response.StatusCode = vm.Code;
        return View("Error", vm);
    }
}
