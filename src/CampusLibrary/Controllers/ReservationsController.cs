using CampusLibrary.Data;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Queue for books that have no free copy.</summary>
[Route("reservations")]
public class ReservationsController : AppController
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;
    private readonly CirculationService _circulation;

    public ReservationsController(AppDbContext db, CatalogService catalog, CirculationService circulation)
    {
        _db = db;
        _catalog = catalog;
        _circulation = circulation;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? scope)
    {
        var scopeAll = IsLibrarian && scope == "all";
        var q = _db.Reservations.AsNoTracking().AsQueryable();
        if (!scopeAll) q = q.Where(r => r.UserId == UserId);
        var items = await _catalog.ReservationRows(q
            .OrderBy(r => r.Status == ReservationStatus.Ready ? 0 : r.Status == ReservationStatus.Waiting ? 1 : 2)
            .ThenByDescending(r => r.CreatedAt).Take(100)).ToListAsync();
        return View(new ReservationsIndexVm { Items = items, ScopeAll = scopeAll });
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, string? back)
    {
        Flash(await _circulation.CancelReservationAsync(id, UserId, IsLibrarian));
        return Back(back, "/reservations");
    }
}
