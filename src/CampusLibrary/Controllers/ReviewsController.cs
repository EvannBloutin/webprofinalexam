using CampusLibrary.Data;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Controllers;

/// <summary>Reviews: one per member and book (create or update), delete by the author or a librarian.</summary>
public class ReviewsController : AppController
{
    private readonly AppDbContext _db;
    public ReviewsController(AppDbContext db) => _db = db;

    [HttpPost("books/{id:int}/review")]
    public async Task<IActionResult> Save(int id, [Bind(Prefix = "Form")] ReviewFormVm form)
    {
        if (!await _db.Books.AnyAsync(b => b.Id == id)) return NotFound();
        if (!ModelState.IsValid)
        {
            Flash("error", ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
            return LocalRedirect($"/books/{id}#reviews");
        }

        var comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim();
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.UserId == UserId && r.BookId == id);
        var existed = review != null;
        if (review == null)
        {
            review = new Review { UserId = UserId, BookId = id };
            _db.Reviews.Add(review);
        }
        review.Rating = form.Rating;
        review.Comment = comment;
        await _db.SaveChangesAsync();
        Flash("success", existed ? "Your review was updated." : "Thanks for your review!");
        return LocalRedirect($"/books/{id}#reviews");
    }

    [HttpPost("reviews/{id:int}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id);
        if (review == null) return NotFound();
        if (review.UserId != UserId && !IsLibrarian) return Forbid();
        var bookId = review.BookId;
        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        Flash("success", "Review deleted.");
        return LocalRedirect($"/books/{bookId}#reviews");
    }
}
