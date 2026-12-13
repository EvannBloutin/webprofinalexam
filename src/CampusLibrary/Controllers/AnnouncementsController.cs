using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Announcements: read by everyone, written by librarians.</summary>
[Route("announcements")]
public class AnnouncementsController : AppController
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;

    public AnnouncementsController(AppDbContext db, CatalogService catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index() =>
        View(await _catalog.AnnouncementRows(_db.Announcements.AsNoTracking()).ToListAsync());

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("new")]
    public IActionResult New() => View("Form", new AnnouncementFormVm());

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("new")]
    public async Task<IActionResult> Create(AnnouncementFormVm vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        _db.Announcements.Add(new Announcement { AuthorId = UserId, Title = vm.Title!.Trim(), Body = vm.Body!.Trim(), Pinned = vm.Pinned });
        await _db.SaveChangesAsync();
        Flash("success", "Announcement published.");
        return LocalRedirect("/announcements");
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await _db.Announcements.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();
        return View("Form", new AnnouncementFormVm { Id = a.Id, Title = a.Title, Body = a.Body, Pinned = a.Pinned });
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("{id:int}/edit")]
    public async Task<IActionResult> Update(int id, AnnouncementFormVm vm)
    {
        vm.Id = id;
        var a = await _db.Announcements.FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();
        if (!ModelState.IsValid) return View("Form", vm);
        a.Title = vm.Title!.Trim();
        a.Body = vm.Body!.Trim();
        a.Pinned = vm.Pinned;
        await _db.SaveChangesAsync();
        Flash("success", "Announcement updated.");
        return LocalRedirect("/announcements");
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await _db.Announcements.FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return NotFound();
        _db.Announcements.Remove(a);
        await _db.SaveChangesAsync();
        Flash("success", "Announcement deleted.");
        return LocalRedirect("/announcements");
    }
}
