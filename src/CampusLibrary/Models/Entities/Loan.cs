namespace CampusLibrary.Models.Entities;

/// <summary>One borrowing of one book by one member. ReturnedAt is null while the book is still out.</summary>
public class Loan
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public DateOnly BorrowedAt { get; set; }
    public DateOnly DueAt { get; set; }
    public DateOnly? ReturnedAt { get; set; }
    public int Renewals { get; set; }
}
