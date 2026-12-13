using System.Globalization;
using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Services;

/// <summary>Builds the dashboard (personal figures for everyone, library figures for librarians).</summary>
public class StatsService
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;

    public StatsService(AppDbContext db, CatalogService catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    public async Task<DashboardVm> BuildAsync(int userId, bool isLibrarian)
    {
        var today = Clock.Today;
        var hour = DateTime.Now.Hour;
        var vm = new DashboardVm
        {
            Greeting = hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening"
        };

        vm.MyActive = await _db.Loans.CountAsync(l => l.UserId == userId && l.ReturnedAt == null);
        vm.MyOverdue = await _db.Loans.CountAsync(l => l.UserId == userId && l.ReturnedAt == null && l.DueAt < today);
        vm.MyReturned = await _db.Loans.CountAsync(l => l.UserId == userId && l.ReturnedAt != null);
        vm.MyFavorites = await _db.Favorites.CountAsync(f => f.UserId == userId);

        vm.MyLoans = await _catalog.LoanRows(_db.Loans.AsNoTracking().Where(l => l.UserId == userId && l.ReturnedAt == null)
            .OrderBy(l => l.DueAt).Take(5)).ToListAsync();
        vm.ReadyHolds = await _catalog.ReservationRows(_db.Reservations.AsNoTracking()
            .Where(r => r.UserId == userId && r.Status == ReservationStatus.Ready).OrderBy(r => r.CreatedAt)).ToListAsync();
        vm.Announcements = await _catalog.AnnouncementRows(_db.Announcements.AsNoTracking()).Take(3).ToListAsync();

        // loans per category
        var perCategory = await _db.Loans.AsNoTracking().GroupBy(l => l.Book.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() }).ToListAsync();
        var categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new { c.Id, c.Name, c.Color }).ToListAsync();
        vm.ByCategory = categories
            .Select(c => new BarVm { Label = c.Name, Color = c.Color, Count = perCategory.FirstOrDefault(x => x.CategoryId == c.Id)?.Count ?? 0 })
            .OrderByDescending(b => b.Count).ThenBy(b => b.Label).ToList();

        // loans per month (last 6 months)
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(-5);
        var dates = await _db.Loans.AsNoTracking().Where(l => l.BorrowedAt >= first).Select(l => l.BorrowedAt).ToListAsync();
        for (var i = 0; i < 6; i++)
        {
            var m = first.AddMonths(i);
            vm.ByMonth.Add(new BarVm
            {
                Label = m.ToString("MMM", CultureInfo.InvariantCulture),
                Count = dates.Count(d => d.Year == m.Year && d.Month == m.Month)
            });
        }

        vm.Popular = await _catalog.MostBorrowedAsync(userId, 5);
        vm.Recent = await _catalog.RecentAsync(userId, 6);

        if (isLibrarian)
        {
            vm.Books = await _db.Books.CountAsync();
            vm.Copies = await _db.Books.SumAsync(b => b.CopiesTotal);
            vm.Categories = await _db.Categories.CountAsync();
            vm.Members = await _db.Users.CountAsync();
            vm.ActiveLoans = await _db.Loans.CountAsync(l => l.ReturnedAt == null);
            vm.OverdueLoans = await _db.Loans.CountAsync(l => l.ReturnedAt == null && l.DueAt < today);
        }
        return vm;
    }
}
