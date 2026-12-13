using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using CampusLibrary.Models.Entities;

namespace CampusLibrary.Helpers;

public static class ClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal p) =>
        int.TryParse(p.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

    public static bool IsLibrarian(this ClaimsPrincipal p) => p.IsInRole(Roles.Librarian);

    public static string DisplayName(this ClaimsPrincipal p) => p.FindFirst(ClaimTypes.Name)?.Value ?? "";

    public static string FirstName(this ClaimsPrincipal p)
    {
        var n = p.DisplayName().Trim();
        var i = n.IndexOf(' ');
        return i > 0 ? n[..i] : n;
    }

    public static string Initials(this ClaimsPrincipal p) => Fmt.Initials(p.DisplayName());

    /// <summary>The identity stored in the authentication cookie.</summary>
    public static ClaimsPrincipal BuildPrincipal(string scheme, int id, string name, string email, bool isAdmin)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, id.ToString()),
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, isAdmin ? Roles.Librarian : Roles.Member)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme));
    }

    public static ClaimsPrincipal BuildPrincipal(User u) =>
        BuildPrincipal(CookieAuthenticationDefaults.AuthenticationScheme, u.Id, u.Name, u.Email, u.IsAdmin);
}
