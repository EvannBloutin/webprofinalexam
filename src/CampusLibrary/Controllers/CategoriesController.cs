using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>CRUD of categories (librarians only).</summary>
[Authorize(Roles = Roles.Librarian)]
[Route("categories")]
public class CategoriesController : AppController
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    [HttpGet("")]
    public async Task<IActionResult> Index() =>
        View(await _db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryRowVm { Id = c.Id, Name = c.Name, Description = c.Description, Color = c.Color, BookCount = c.Books.Count() })
            .ToListAsync());

    [HttpGet("new")]
    public IActionResult New() => View("Form", new CategoryFormVm());

    [HttpPost("new")]
    public async Task<IActionResult> Create(CategoryFormVm vm)
    {
        await ValidateAsync(vm, 0);
        if (!ModelState.IsValid) return View("Form", vm);
        var name = vm.Name!.Trim();
        _db.Categories.Add(new Category { Name = name, Description = Clean(vm.Description), Color = vm.Color! });
        await _db.SaveChangesAsync();
        Flash("success", $"Category \u201c{name}\u201d was created.");
        return LocalRedirect("/categories");
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        return View("Form", new CategoryFormVm { Id = c.Id, Name = c.Name, Description = c.Description, Color = c.Color });
    }

    [HttpPost("{id:int}/edit")]
    public async Task<IActionResult> Update(int id, CategoryFormVm vm)
    {
        vm.Id = id;
        var cat = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (cat == null) return NotFound();
        await ValidateAsync(vm, id);
        if (!ModelState.IsValid) return View("Form", vm);
        cat.Name = vm.Name!.Trim();
        cat.Description = Clean(vm.Description);
        cat.Color = vm.Color!;
        await _db.SaveChangesAsync();
        Flash("success", $"Category \u201c{cat.Name}\u201d was updated.");
        return LocalRedirect("/categories");
    }

    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var cat = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (cat == null) return NotFound();
        var books = await _db.Books.CountAsync(b => b.CategoryId == id);
        if (books > 0)
        {
            Flash("error", $"\u201c{cat.Name}\u201d still holds {books} {Fmt.Plural(books, "book")}. Move or delete them first.");
            return LocalRedirect("/categories");
        }
        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        Flash("success", $"Category \u201c{cat.Name}\u201d was deleted.");
        return LocalRedirect("/categories");
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task ValidateAsync(CategoryFormVm vm, int exceptId)
    {
        var name = (vm.Name ?? "").Trim();
        if (name.Length > 0 && await _db.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId))
            ModelState.AddModelError(nameof(CategoryFormVm.Name), "Another category already uses this name.");
    }
}
