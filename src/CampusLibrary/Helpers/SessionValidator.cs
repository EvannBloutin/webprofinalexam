using CampusLibrary.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Helpers;

/// <summary>
/// Runs on every request: the cookie is only trusted while the account still exists. If a librarian deletes
/// an account or changes a role, the change takes effect immediately (no stale session).
/// </summary>
public static class SessionValidator
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var id = principal?.GetUserId() ?? 0;
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var user = await db.Users.AsNoTracking().Where(u => u.Id == id)
            .Select(u => new { u.Id, u.Name, u.Email, u.IsAdmin }).FirstOrDefaultAsync();

        if (user == null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        if (principal!.IsLibrarian() != user.IsAdmin || principal!.DisplayName() != user.Name)
        {
            context.ReplacePrincipal(ClaimsExtensions.BuildPrincipal(CookieAuthenticationDefaults.AuthenticationScheme,
                user.Id, user.Name, user.Email, user.IsAdmin));
            context.ShouldRenew = true;
        }
    }
}
