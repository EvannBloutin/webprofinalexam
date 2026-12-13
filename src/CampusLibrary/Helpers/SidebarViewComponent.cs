using CampusLibrary.Data;
using CampusLibrary.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Helpers;

public class SidebarModel
{
    public string Active { get; set; } = "";
    public int ActiveLoans { get; set; }
    public int ReadyHolds { get; set; }
}

/// <summary>The sidebar, with the live counters (my active loans, reservations ready to borrow).</summary>
public class SidebarViewComponent : ViewComponent
{
    private readonly AppDbContext _db;
    public SidebarViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync(string? active)
    {
        var id = UserClaimsPrincipal.GetUserId();
        return View(new SidebarModel
        {
            Active = active ?? "",
            ActiveLoans = await _db.Loans.CountAsync(l => l.UserId == id && l.ReturnedAt == null),
            ReadyHolds = await _db.Reservations.CountAsync(r => r.UserId == id && r.Status == ReservationStatus.Ready)
        });
    }
}
