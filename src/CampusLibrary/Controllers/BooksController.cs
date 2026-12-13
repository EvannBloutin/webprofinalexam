using System.Text.RegularExpressions;
using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Catalogue: search and detail pages for everyone, CRUD for librarians, borrow and reserve for members.</summary>
[Route("books")]
public class BooksController : AppController
{
    private static readonly Regex IsbnPattern = new(@"^(\d{9}[\dX]|\d{13})$", RegexOptions.Compiled);
    private static readonly Regex CoverPattern = new(@"^(https?://|/assets/).{3,480}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;
    private readonly CirculationService _circulation;

    public BooksController(AppDbContext db, CatalogService catalog, CirculationService circulation)
    {
        _db = db;
        _catalog = catalog;
        _circulation = circulation;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] BookQuery query)
    {
        var vm = new BooksIndexVm
        {
            Query = query,
            Result = await _catalog.SearchAsync(query, UserId),
            Categories = await CategoryChoicesAsync()
        };
        return View(vm);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Show(int id)
    {
        var vm = await _catalog.BuildBookPageAsync(id, UserId);
        return vm == null ? NotFound() : View(vm);
    }

    // ---- create / update / delete (librarians) ------------------------------------------------------------

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("new")]
    public async Task<IActionResult> New()
    {
        await LoadCategoriesAsync();
        return View("Form", new BookFormVm());
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("new")]
    public async Task<IActionResult> Create(BookFormVm vm)
    {
        await ValidateAsync(vm, 0);
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View("Form", vm);
        }

        var book = new Book
        {
            CategoryId = vm.CategoryId!.Value,
            Title = vm.Title!.Trim(),
            Author = vm.Author!.Trim(),
            Isbn = vm.Isbn!,
            Description = Clean(vm.Description),
            PublishedYear = vm.PublishedYear,
            CoverUrl = Clean(vm.CoverUrl),
            CopiesTotal = vm.CopiesTotal,
            CopiesAvailable = vm.CopiesTotal
        };
        _db.Books.Add(book);
        await _db.SaveChangesAsync();
        Flash("success", $"\u201c{book.Title}\u201d was added to the catalogue.");
        return LocalRedirect($"/books/{book.Id}");
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var b = await _db.Books.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (b == null) return NotFound();
        await LoadCategoriesAsync();
        return View("Form", new BookFormVm
        {
            Id = b.Id, CategoryId = b.CategoryId, Title = b.Title, Author = b.Author, Isbn = b.Isbn,
            Description = b.Description, PublishedYear = b.PublishedYear, CoverUrl = b.CoverUrl, CopiesTotal = b.CopiesTotal
        });
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("{id:int}/edit")]
    public async Task<IActionResult> Update(int id, BookFormVm vm)
    {
        vm.Id = id;
        var book = await _db.Books.FirstOrDefaultAsync(x => x.Id == id);
        if (book == null) return NotFound();

        await ValidateAsync(vm, id);
        var onLoan = book.CopiesTotal - book.CopiesAvailable;
        if (vm.CopiesTotal < onLoan)
            ModelState.AddModelError(nameof(BookFormVm.CopiesTotal),
                $"Total copies cannot be lower than the {onLoan} copy(ies) currently on loan.");
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View("Form", vm);
        }

        book.CategoryId = vm.CategoryId!.Value;
        book.Title = vm.Title!.Trim();
        book.Author = vm.Author!.Trim();
        book.Isbn = vm.Isbn!;
        book.Description = Clean(vm.Description);
        book.PublishedYear = vm.PublishedYear;
        book.CoverUrl = Clean(vm.CoverUrl);
        book.CopiesTotal = vm.CopiesTotal;
        book.CopiesAvailable = vm.CopiesTotal - onLoan;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            Flash("error", "Someone borrowed or returned this book while you were editing it. Please try again.");
            return LocalRedirect($"/books/{id}/edit");
        }
        await _circulation.RebalanceQueueAsync(id);   // new free copies go to the queue
        Flash("success", $"\u201c{book.Title}\u201d was updated.");
        return LocalRedirect($"/books/{id}");
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FirstOrDefaultAsync(x => x.Id == id);
        if (book == null) return NotFound();
        _db.Books.Remove(book);   // loans, reviews, favorites and reservations are removed by ON DELETE CASCADE
        await _db.SaveChangesAsync();
        Flash("success", $"\u201c{book.Title}\u201d was deleted from the catalogue.");
        return LocalRedirect("/books");
    }

    // ---- circulation (members) ----------------------------------------------------------------------------

    [HttpPost("{id:int}/borrow")]
    public async Task<IActionResult> Borrow(int id, string? back)
    {
        Flash(await _circulation.BorrowAsync(UserId, id));
        return Back(back, $"/books/{id}");
    }

    [HttpPost("{id:int}/reserve")]
    public async Task<IActionResult> Reserve(int id, string? back)
    {
        Flash(await _circulation.ReserveAsync(UserId, id));
        return Back(back, $"/books/{id}");
    }

    // ---- helpers ------------------------------------------------------------------------------------------

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task<List<(int Id, string Name)>> CategoryChoicesAsync() =>
        (await _db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync())
        .Select(c => (c.Id, c.Name)).ToList();

    private async Task LoadCategoriesAsync() =>
        ViewData["Categories"] = (await CategoryChoicesAsync())
            .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();

    private async Task ValidateAsync(BookFormVm vm, int exceptId)
    {
        var isbn = (vm.Isbn ?? "").Replace("-", "").Replace(" ", "").ToUpperInvariant();
        vm.Isbn = isbn;
        ModelState.Remove(nameof(BookFormVm.Isbn));
        if (!IsbnPattern.IsMatch(isbn))
            ModelState.AddModelError(nameof(BookFormVm.Isbn), "Enter a valid ISBN-10 or ISBN-13 (digits only, hyphens allowed).");
        else if (await _db.Books.AnyAsync(b => b.Isbn == isbn && b.Id != exceptId))
            ModelState.AddModelError(nameof(BookFormVm.Isbn), "Another book already uses this ISBN.");

        var categoryId = vm.CategoryId ?? 0;
        if (categoryId > 0 && !await _db.Categories.AnyAsync(c => c.Id == categoryId))
            ModelState.AddModelError(nameof(BookFormVm.CategoryId), "Choose a category.");
        if (vm.PublishedYear is { } y && (y < 1000 || y > DateTime.Now.Year + 1))
            ModelState.AddModelError(nameof(BookFormVm.PublishedYear), "Enter a valid year.");
        if (!string.IsNullOrWhiteSpace(vm.CoverUrl) && !CoverPattern.IsMatch(vm.CoverUrl.Trim()))
            ModelState.AddModelError(nameof(BookFormVm.CoverUrl), "Use an http(s) link to an image.");
    }
}
