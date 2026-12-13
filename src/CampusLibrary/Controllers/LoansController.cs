using System.Text;
using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Loan history with status filters; return, renew and delete; CSV export for librarians.</summary>
[Route("loans")]
public class LoansController : AppController
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;
    private readonly CirculationService _circulation;

    public LoansController(AppDbContext db, CatalogService catalog, CirculationService circulation)
    {
        _db = db;
        _catalog = catalog;
        _circulation = circulation;
    }

    private IQueryable<Loan> Filter(IQueryable<Loan> loans, string status, bool scopeAll)
    {
        var today = Clock.Today;
        if (!scopeAll) loans = loans.Where(l => l.UserId == UserId);
        return status switch
        {
            "active" => loans.Where(l => l.ReturnedAt == null),
            "overdue" => loans.Where(l => l.ReturnedAt == null && l.DueAt < today),
            "returned" => loans.Where(l => l.ReturnedAt != null),
            _ => loans
        };
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? status, string? scope, int page = 1)
    {
        status = status is "active" or "overdue" or "returned" ? status : "all";
        var scopeAll = IsLibrarian && scope != "mine";
        page = Math.Max(1, page);

        var loans = Filter(_db.Loans.AsNoTracking(), status, scopeAll);
        var total = await loans.CountAsync();
        var items = await _catalog.LoanRows(loans
            .OrderBy(l => l.ReturnedAt != null).ThenBy(l => l.DueAt).ThenByDescending(l => l.Id)
            .Skip((page - 1) * Rules.PageSize).Take(Rules.PageSize)).ToListAsync();

        return View(new LoansIndexVm
        {
            Status = status,
            ScopeAll = scopeAll,
            Result = new PageResult<LoanRowVm> { Items = items, Total = total, Page = page }
        });
    }

    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> Return(int id, string? back)
    {
        Flash(await _circulation.ReturnAsync(id, UserId, IsLibrarian));
        return Back(back, "/loans");
    }

    [HttpPost("{id:int}/renew")]
    public async Task<IActionResult> Renew(int id, string? back)
    {
        Flash(await _circulation.RenewAsync(id, UserId, IsLibrarian));
        return Back(back, "/loans");
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id, string? back)
    {
        Flash(await _circulation.DeleteLoanAsync(id));
        return Back(back, "/loans");
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        var rows = await _catalog.LoanRows(_db.Loans.AsNoTracking().OrderByDescending(l => l.BorrowedAt).ThenByDescending(l => l.Id)).ToListAsync();
        var sb = new StringBuilder("Member,Book,Borrowed,Due,Returned,Renewals,Late days,Fine (Rp)\r\n");
        foreach (var l in rows)
            sb.Append(string.Join(',', Csv(l.UserName), Csv(l.BookTitle), l.BorrowedAt.ToString("yyyy-MM-dd"), l.DueAt.ToString("yyyy-MM-dd"),
                l.ReturnedAt?.ToString("yyyy-MM-dd") ?? "", l.Renewals, l.LateDays, l.Fine)).Append("\r\n");
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv; charset=utf-8",
            $"loans-{Clock.Today:yyyy-MM-dd}.csv");
    }

    /// <summary>Quotes a CSV field and neutralises spreadsheet formulas (=, +, -, @).</summary>
    private static string Csv(string s)
    {
        if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
