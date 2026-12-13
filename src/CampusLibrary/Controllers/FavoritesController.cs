using CampusLibrary.Data;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Wish list: add, list and remove favorite books.</summary>
public class FavoritesController : AppController
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;

    public FavoritesController(AppDbContext db, CatalogService catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    [HttpGet("favorites")]
    public async Task<IActionResult> Index([FromQuery] BookQuery query)
    {
        var vm = new BooksIndexVm
        {
            Title = "Favorites",
            Query = query,
            Result = await _catalog.SearchAsync(query, UserId, favoritesOnly: true, size: 24)
        };
        return View("~/Views/Books/Index.cshtml", vm);
    }

    [HttpPost("books/{id:int}/favorite")]
    public async Task<IActionResult> Toggle(int id, string? back)
    {
        if (!await _db.Books.AnyAsync(b => b.Id == id)) return NotFound();
        var fav = await _db.Favorites.FirstOrDefaultAsync(f => f.UserId == UserId && f.BookId == id);
        if (fav == null)
        {
            _db.Favorites.Add(new Favorite { UserId = UserId, BookId = id });
            Flash("success", "Added to your favorites.");
        }
        else
        {
            _db.Favorites.Remove(fav);
            Flash("success", "Removed from your favorites.");
        }
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // a double click inserted the same favorite twice: the unique index refused the second one, nothing to do
        }
        return Back(back, $"/books/{id}");
    }
}
