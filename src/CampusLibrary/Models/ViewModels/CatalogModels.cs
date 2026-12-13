using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;

namespace CampusLibrary.Models.ViewModels;

public class PageResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; } = 1;
    public int Size { get; set; } = Rules.PageSize;
    public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)Size));
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < Pages;
}

/// <summary>Arguments of the catalogue page (search box, filters, sort, page number).</summary>
public class BookQuery
{
    public string? Q { get; set; }
    public int Category { get; set; }
    public string? Sort { get; set; }
    public bool Available { get; set; }
    public int Page { get; set; } = 1;
}

public record CoverVm(int Id, string Title, string Author, string? Isbn, string? Url, string Color);

/// <summary>Everything a book card needs; filled with a single SQL query (projection).</summary>
public class BookCardVm
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string? CoverUrl { get; set; }
    public int? PublishedYear { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string CategoryColor { get; set; } = "#4C5BD4";
    public int CopiesTotal { get; set; }
    public int CopiesAvailable { get; set; }
    public double AvgRating { get; set; }
    public int ReviewCount { get; set; }
    public int LoanCount { get; set; }
    public bool IsFavorite { get; set; }

    public bool Available => CopiesAvailable > 0;
    public CoverVm Cover => new(Id, Title, Author, Isbn, CoverUrl, CategoryColor);
}

public class ReviewRowVm
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = "";
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class LoanRowVm
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = "";
    public int BookId { get; set; }
    public string BookTitle { get; set; } = "";
    public string BookAuthor { get; set; } = "";
    public string BookIsbn { get; set; } = "";
    public string? BookCoverUrl { get; set; }
    public string CategoryColor { get; set; } = "#4C5BD4";
    public DateOnly BorrowedAt { get; set; }
    public DateOnly DueAt { get; set; }
    public DateOnly? ReturnedAt { get; set; }
    public int Renewals { get; set; }
    public bool OthersWaiting { get; set; }

    public bool Active => ReturnedAt == null;
    public int DaysLeft => DueAt.DayNumber - Clock.Today.DayNumber;
    public int OverdueDays => Active ? Math.Max(0, Clock.Today.DayNumber - DueAt.DayNumber) : 0;
    public bool Overdue => OverdueDays > 0;
    public bool DueSoon => Active && !Overdue && DaysLeft <= 3;
    public int LateDays => ReturnedAt is { } r ? Math.Max(0, r.DayNumber - DueAt.DayNumber) : OverdueDays;
    public int Fine => LateDays * Rules.FinePerDay;
    public bool CanRenew => Active && !Overdue && Renewals < Rules.MaxRenewals && !OthersWaiting;
    public string Status => !Active ? "RETURNED" : Overdue ? "OVERDUE" : "ACTIVE";
    public CoverVm Cover => new(BookId, BookTitle, BookAuthor, BookIsbn, BookCoverUrl, CategoryColor);
}

public class ReservationRowVm
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = "";
    public int BookId { get; set; }
    public string BookTitle { get; set; } = "";
    public string BookAuthor { get; set; } = "";
    public string BookIsbn { get; set; } = "";
    public string? BookCoverUrl { get; set; }
    public string CategoryColor { get; set; } = "#4C5BD4";
    public ReservationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public int Position { get; set; }

    public bool Open => Status == ReservationStatus.Waiting || Status == ReservationStatus.Ready;
    public bool Ready => Status == ReservationStatus.Ready;
    public CoverVm Cover => new(BookId, BookTitle, BookAuthor, BookIsbn, BookCoverUrl, CategoryColor);
}

public class AnnouncementRowVm
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Pinned { get; set; }
    public DateTime CreatedAt { get; set; }
    public string AuthorName { get; set; } = "";
}

public class CategoryRowVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Color { get; set; } = "#4C5BD4";
    public int BookCount { get; set; }
}

public class MemberRowVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ActiveLoans { get; set; }
    public string Role => IsAdmin ? "Librarian" : "Member";
    public string Initials => Fmt.Initials(Name);
}

public class BookPageVm
{
    public BookCardVm Book { get; set; } = null!;
    public string? Description { get; set; }
    public LoanRowVm? ActiveLoan { get; set; }
    public ReservationRowVm? MyReservation { get; set; }
    public bool CanBorrow { get; set; }
    public bool LimitReached { get; set; }
    public bool HeldForOthers { get; set; }
    public ReviewRowVm? MyReview { get; set; }
    public List<ReviewRowVm> Reviews { get; set; } = new();
    public List<BookCardVm> Related { get; set; } = new();
    public ReviewFormVm Form { get; set; } = new();
}

public class BarVm
{
    public string Label { get; set; } = "";
    public string Color { get; set; } = "#4C5BD4";
    public int Count { get; set; }
}

public class DashboardVm
{
    public string Greeting { get; set; } = "";
    public int MyActive { get; set; }
    public int MyOverdue { get; set; }
    public int MyReturned { get; set; }
    public int MyFavorites { get; set; }
    public List<ReservationRowVm> ReadyHolds { get; set; } = new();
    public List<LoanRowVm> MyLoans { get; set; } = new();
    public List<AnnouncementRowVm> Announcements { get; set; } = new();
    public List<BarVm> ByCategory { get; set; } = new();
    public List<BarVm> ByMonth { get; set; } = new();
    public List<BookCardVm> Popular { get; set; } = new();
    public List<BookCardVm> Recent { get; set; } = new();

    // librarian figures
    public int Books { get; set; }
    public int Copies { get; set; }
    public int Categories { get; set; }
    public int Members { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }

    public int MaxCategory => ByCategory.Count == 0 ? 0 : ByCategory.Max(b => b.Count);
    public int MaxMonth => ByMonth.Count == 0 ? 0 : ByMonth.Max(b => b.Count);
}
