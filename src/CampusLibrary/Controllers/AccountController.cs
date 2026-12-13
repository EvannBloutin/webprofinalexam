using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Registration, login and logout (cookie authentication).</summary>
[AllowAnonymous]
public class AccountController : AppController
{
    private readonly AppDbContext _db;
    private readonly PasswordService _passwords;

    public AccountController(AppDbContext db, PasswordService passwords)
    {
        _db = db;
        _passwords = passwords;
    }

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect("/dashboard");
        return View(new LoginVm { ReturnUrl = returnUrl });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var email = vm.Email!.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        // always run one hash verification, so the response time does not reveal whether the e-mail exists
        var passwordOk = _passwords.Verify(vm.Password!, user?.PasswordHash ?? _passwords.DummyHash);
        if (user == null || !passwordOk)
        {
            ModelState.AddModelError(string.Empty, "Incorrect e-mail or password.");
            return View(new LoginVm { Email = vm.Email, RememberMe = vm.RememberMe, ReturnUrl = vm.ReturnUrl });
        }

        await SignInAsync(user, vm.RememberMe);
        Flash("success", $"Welcome back, {user.Name}.");
        return Back(vm.ReturnUrl, "/dashboard");
    }

    [HttpGet("register")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect("/dashboard");
        return View(new RegisterVm());
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        var email = (vm.Email ?? "").Trim().ToLowerInvariant();
        if (ModelState.GetFieldValidationState(nameof(RegisterVm.Email)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && await _db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(RegisterVm.Email), "An account already uses this e-mail.");
        if (!ModelState.IsValid) return View(vm);

        var user = new User
        {
            Name = vm.Name!.Trim(),
            Email = email,
            PasswordHash = _passwords.Hash(vm.Password!),
            IsAdmin = false
        };
        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(RegisterVm.Email), "An account already uses this e-mail.");
            return View(vm);
        }

        await SignInAsync(user, false);
        Flash("success", "Your account is ready. Welcome to Campus Library!");
        return LocalRedirect("/dashboard");
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Flash("info", "You have been logged out.");
        return LocalRedirect("/login");
    }

    private Task SignInAsync(User user, bool persistent) =>
        HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimsExtensions.BuildPrincipal(user),
            new AuthenticationProperties { IsPersistent = persistent, AllowRefresh = true });
}
