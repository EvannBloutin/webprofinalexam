using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>CRUD of accounts and roles (librarians only).</summary>
[Authorize(Roles = Roles.Librarian)]
[Route("members")]
public class MembersController : AppController
{
    private readonly AppDbContext _db;
    private readonly PasswordService _passwords;

    public MembersController(AppDbContext db, PasswordService passwords)
    {
        _db = db;
        _passwords = passwords;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        var users = _db.Users.AsNoTracking().AsQueryable();
        var term = (q ?? "").Trim().ToLower();
        if (term.Length > 0) users = users.Where(u => u.Name.ToLower().Contains(term) || u.Email.ToLower().Contains(term));
        page = Math.Max(1, page);
        var total = await users.CountAsync();
        var items = await users.OrderBy(u => u.Name.ToLower()).Skip((page - 1) * Rules.PageSize).Take(Rules.PageSize)
            .Select(u => new MemberRowVm
            {
                Id = u.Id, Name = u.Name, Email = u.Email, IsAdmin = u.IsAdmin, CreatedAt = u.CreatedAt,
                ActiveLoans = u.Loans.Count(l => l.ReturnedAt == null)
            }).ToListAsync();
        return View(new MembersIndexVm { Q = q, Result = new PageResult<MemberRowVm> { Items = items, Total = total, Page = page } });
    }

    [HttpGet("new")]
    public IActionResult New() => View("Form", new MemberFormVm());

    [HttpPost("new")]
    public async Task<IActionResult> Create(MemberFormVm vm)
    {
        if (string.IsNullOrEmpty(vm.Password) || vm.Password.Length < 8)
            ModelState.AddModelError(nameof(MemberFormVm.Password), "Use at least 8 characters.");
        await ValidateEmailAsync(vm, 0);
        if (!ModelState.IsValid) return View("Form", vm);

        var name = vm.Name!.Trim();
        _db.Users.Add(new User
        {
            Name = name, Email = vm.Email!.Trim().ToLowerInvariant(),
            PasswordHash = _passwords.Hash(vm.Password!), IsAdmin = vm.IsAdmin
        });
        await _db.SaveChangesAsync();
        Flash("success", $"Account created for {name}.");
        return LocalRedirect("/members");
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (u == null) return NotFound();
        return View("Form", new MemberFormVm { Id = u.Id, Name = u.Name, Email = u.Email, IsAdmin = u.IsAdmin });
    }

    [HttpPost("{id:int}/edit")]
    public async Task<IActionResult> Update(int id, MemberFormVm vm)
    {
        vm.Id = id;
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (user == null) return NotFound();
        if (!string.IsNullOrEmpty(vm.Password) && vm.Password.Length < 8)
            ModelState.AddModelError(nameof(MemberFormVm.Password), "Use at least 8 characters, or leave empty to keep the current one.");
        if (id == UserId && !vm.IsAdmin)
            ModelState.AddModelError(nameof(MemberFormVm.IsAdmin), "You cannot remove your own librarian role.");
        await ValidateEmailAsync(vm, id);
        if (!ModelState.IsValid) return View("Form", vm);

        user.Name = vm.Name!.Trim();
        user.Email = vm.Email!.Trim().ToLowerInvariant();
        user.IsAdmin = vm.IsAdmin;
        if (!string.IsNullOrEmpty(vm.Password)) user.PasswordHash = _passwords.Hash(vm.Password);
        await _db.SaveChangesAsync();
        Flash("success", $"Account of {user.Name} was updated.");
        return LocalRedirect("/members");
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (user == null) return NotFound();
        if (id == UserId)
        {
            Flash("error", "You cannot delete your own account.");
            return LocalRedirect("/members");
        }
        var active = await _db.Loans.CountAsync(l => l.UserId == id && l.ReturnedAt == null);
        if (active > 0)
        {
            Flash("error", $"{user.Name} still has {active} active loan(s). Ask for the books back first.");
            return LocalRedirect("/members");
        }
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        Flash("success", $"Account of {user.Name} was deleted.");
        return LocalRedirect("/members");
    }

    private async Task ValidateEmailAsync(MemberFormVm vm, int exceptId)
    {
        var email = (vm.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length > 0 && ModelState.GetFieldValidationState(nameof(MemberFormVm.Email)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && await _db.Users.AnyAsync(u => u.Email == email && u.Id != exceptId))
            ModelState.AddModelError(nameof(MemberFormVm.Email), "Another account already uses this e-mail.");
    }
}
