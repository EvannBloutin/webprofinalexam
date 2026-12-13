using System.ComponentModel.DataAnnotations;

namespace CampusLibrary.Models.Entities;

public class Book
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string? Description { get; set; }
    public int? PublishedYear { get; set; }
    public string? CoverUrl { get; set; }
    public int CopiesTotal { get; set; } = 1;

    /// <summary>
    /// Free copies. It is an optimistic-concurrency token: if two members try to take the last copy at the same
    /// time, the second UPDATE matches no row and EF Core raises DbUpdateConcurrencyException.
    /// </summary>
    [ConcurrencyCheck]
    public int CopiesAvailable { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<Favorite> Favorites { get; set; } = new List<Favorite>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
