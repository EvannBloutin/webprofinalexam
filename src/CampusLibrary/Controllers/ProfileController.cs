using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>The logged-in user edits their own name, e-mail and password.</summary>
[Route("profile")]
public class ProfileController : AppController
{
    private readonly AppDbContext _db;
    private readonly PasswordService _passwords;

    public ProfileController(AppDbContext db, PasswordService passwords)
    {
        _db = db;
        _passwords = passwords;
    }

    [HttpGet("")]
    public async Task<IActionResult> Edit()
    {
        var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == UserId);
        if (u == null) return NotFound();
        return View(new ProfilePageVm { Profile = new ProfileVm { Name = u.Name, Email = u.Email } });
    }

    [HttpPost("")]
    public async Task<IActionResult> Update([Bind(Prefix = "Profile")] ProfileVm profile)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == UserId);
        if (user == null) return NotFound();

        var email = (profile.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length > 0 && ModelState.GetFieldValidationState("Profile.Email") != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && await _db.Users.AnyAsync(u => u.Email == email && u.Id != user.Id))
            ModelState.AddModelError("Profile.Email", "Another account already uses this e-mail.");
        if (!ModelState.IsValid) return View("Edit", new ProfilePageVm { Profile = profile });

        user.Name = profile.Name!.Trim();
        user.Email = email;
        await _db.SaveChangesAsync();

        // refresh the identity stored in the cookie (name shown in the sidebar)
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, ClaimsExtensions.BuildPrincipal(user),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
        Flash("success", "Your profile was updated.");
        return LocalRedirect("/profile");
    }

    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "Change")] PasswordVm change)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == UserId);
        if (user == null) return NotFound();

        if (!string.IsNullOrEmpty(change.Current) && !_passwords.Verify(change.Current, user.PasswordHash))
            ModelState.AddModelError("Change.Current", "Your current password is incorrect.");
        if (!ModelState.IsValid)
            return View("Edit", new ProfilePageVm { Profile = new ProfileVm { Name = user.Name, Email = user.Email } });

        user.PasswordHash = _passwords.Hash(change.Password!);
        await _db.SaveChangesAsync();
        Flash("success", "Your password was changed.");
        return LocalRedirect("/profile");
    }
}
