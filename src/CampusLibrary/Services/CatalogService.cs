using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Services;

/// <summary>Read side of the catalogue: search, filters, sorting, pagination, book pages and shared read models.</summary>
public class CatalogService
{
    private readonly AppDbContext _db;
    public CatalogService(AppDbContext db) => _db = db;

    /// <summary>One SQL query fills every field of a book card (rating, loan count, favorite flag...).</summary>
    public IQueryable<BookCardVm> Project(IQueryable<Book> books, int viewerId) =>
        books.Select(b => new BookCardVm
        {
            Id = b.Id,
            Title = b.Title,
            Author = b.Author,
            Isbn = b.Isbn,
            CoverUrl = b.CoverUrl,
            PublishedYear = b.PublishedYear,
            CategoryId = b.CategoryId,
            CategoryName = b.Category.Name,
            CategoryColor = b.Category.Color,
            CopiesTotal = b.CopiesTotal,
            CopiesAvailable = b.CopiesAvailable,
            AvgRating = b.Reviews.Average(r => (double?)r.Rating) ?? 0,
            ReviewCount = b.Reviews.Count(),
            LoanCount = b.Loans.Count(),
            IsFavorite = b.Favorites.Any(f => f.UserId == viewerId)
        });

    public async Task<PageResult<BookCardVm>> SearchAsync(BookQuery query, int viewerId, bool favoritesOnly = false, int size = Rules.PageSize)
    {
        var books = _db.Books.AsNoTracking().AsQueryable();
        var q = (query.Q ?? "").Trim();
        if (q.Length > 0)
        {
            var lower = q.ToLower();
            books = books.Where(b => b.Title.ToLower().Contains(lower) || b.Author.ToLower().Contains(lower) || b.Isbn.Contains(q));
        }
        if (query.Category > 0) books = books.Where(b => b.CategoryId == query.Category);
        if (query.Available) books = books.Where(b => b.CopiesAvailable > 0);
        if (favoritesOnly) books = books.Where(b => b.Favorites.Any(f => f.UserId == viewerId));

        IOrderedQueryable<Book> ordered = (query.Sort ?? "") switch
        {
            "title" => books.OrderBy(b => b.Title.ToLower()),
            "author" => books.OrderBy(b => b.Author.ToLower()).ThenBy(b => b.Title.ToLower()),
            "year" => books.OrderByDescending(b => b.PublishedYear).ThenBy(b => b.Title.ToLower()),
            "rating" => books.OrderByDescending(b => b.Reviews.Average(r => (double?)r.Rating) ?? 0)
                             .ThenByDescending(b => b.Reviews.Count()).ThenBy(b => b.Title.ToLower()),
            "popular" => books.OrderByDescending(b => b.Loans.Count()).ThenBy(b => b.Title.ToLower()),
            _ => books.OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id)
        };

        var page = Math.Max(1, query.Page);
        var total = await books.CountAsync();
        var items = await Project(ordered.Skip((page - 1) * size).Take(size), viewerId).ToListAsync();
        return new PageResult<BookCardVm> { Items = items, Total = total, Page = page, Size = size };
    }

    public Task<List<BookCardVm>> MostBorrowedAsync(int viewerId, int n) =>
        Project(_db.Books.AsNoTracking().OrderByDescending(b => b.Loans.Count()).ThenBy(b => b.Title.ToLower()).Take(n), viewerId).ToListAsync();

    public Task<List<BookCardVm>> RecentAsync(int viewerId, int n) =>
        Project(_db.Books.AsNoTracking().OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id).Take(n), viewerId).ToListAsync();

    public Task<List<BookCardVm>> RelatedAsync(int viewerId, int categoryId, int exceptId, int n) =>
        Project(_db.Books.AsNoTracking().Where(b => b.CategoryId == categoryId && b.Id != exceptId)
            .OrderByDescending(b => b.Loans.Count()).ThenBy(b => b.Title.ToLower()).Take(n), viewerId).ToListAsync();

    public Task<BookCardVm?> FindCardAsync(int id, int viewerId) =>
        Project(_db.Books.AsNoTracking().Where(b => b.Id == id), viewerId).FirstOrDefaultAsync();

    // ---- read models shared by several pages -------------------------------------------------------------

    public IQueryable<LoanRowVm> LoanRows(IQueryable<Loan> loans) =>
        loans.Select(l => new LoanRowVm
        {
            Id = l.Id,
            UserId = l.UserId,
            UserName = l.User.Name,
            BookId = l.BookId,
            BookTitle = l.Book.Title,
            BookAuthor = l.Book.Author,
            BookIsbn = l.Book.Isbn,
            BookCoverUrl = l.Book.CoverUrl,
            CategoryColor = l.Book.Category.Color,
            BorrowedAt = l.BorrowedAt,
            DueAt = l.DueAt,
            ReturnedAt = l.ReturnedAt,
            Renewals = l.Renewals,
            OthersWaiting = l.Book.Reservations.Any(r => r.UserId != l.UserId &&
                (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready))
        });

    public IQueryable<ReservationRowVm> ReservationRows(IQueryable<Reservation> reservations) =>
        reservations.Select(r => new ReservationRowVm
        {
            Id = r.Id,
            UserId = r.UserId,
            UserName = r.User.Name,
            BookId = r.BookId,
            BookTitle = r.Book.Title,
            BookAuthor = r.Book.Author,
            BookIsbn = r.Book.Isbn,
            BookCoverUrl = r.Book.CoverUrl,
            CategoryColor = r.Book.Category.Color,
            Status = r.Status,
            CreatedAt = r.CreatedAt,
            Position = r.Book.Reservations.Count(x => x.Status == ReservationStatus.Waiting &&
                (x.CreatedAt < r.CreatedAt || (x.CreatedAt == r.CreatedAt && x.Id <= r.Id)))
        });

    public IQueryable<AnnouncementRowVm> AnnouncementRows(IQueryable<Announcement> items) =>
        items.OrderByDescending(a => a.Pinned).ThenByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Select(a => new AnnouncementRowVm
            {
                Id = a.Id, Title = a.Title, Body = a.Body, Pinned = a.Pinned, CreatedAt = a.CreatedAt, AuthorName = a.Author.Name
            });

    /// <summary>Number of copies a member can take right now (copies held for other members' reservations do not count).</summary>
    public async Task<int> FreeCopiesForAsync(int bookId, int userId, int copiesAvailable)
    {
        var held = await _db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.Ready && r.UserId != userId);
        return copiesAvailable - held;
    }

    public async Task<BookPageVm?> BuildBookPageAsync(int id, int viewerId, ReviewFormVm? form = null)
    {
        var card = await FindCardAsync(id, viewerId);
        if (card == null) return null;

        var vm = new BookPageVm { Book = card };
        vm.Description = await _db.Books.AsNoTracking().Where(b => b.Id == id).Select(b => b.Description).FirstOrDefaultAsync();
        vm.ActiveLoan = await LoanRows(_db.Loans.AsNoTracking().Where(l => l.UserId == viewerId && l.BookId == id && l.ReturnedAt == null)).FirstOrDefaultAsync();
        vm.MyReservation = await ReservationRows(_db.Reservations.AsNoTracking().Where(r => r.UserId == viewerId && r.BookId == id &&
            (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready))).FirstOrDefaultAsync();

        var activeCount = await _db.Loans.CountAsync(l => l.UserId == viewerId && l.ReturnedAt == null);
        var free = await FreeCopiesForAsync(id, viewerId, card.CopiesAvailable);
        vm.LimitReached = activeCount >= Rules.MaxActiveLoans;
        vm.HeldForOthers = card.CopiesAvailable > 0 && free <= 0;
        vm.CanBorrow = vm.ActiveLoan == null && free > 0 && !vm.LimitReached;

        vm.Reviews = await _db.Reviews.AsNoTracking().Where(r => r.BookId == id)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Select(r => new ReviewRowVm { Id = r.Id, UserId = r.UserId, UserName = r.User.Name, Rating = r.Rating, Comment = r.Comment, CreatedAt = r.CreatedAt })
            .ToListAsync();
        vm.MyReview = vm.Reviews.FirstOrDefault(r => r.UserId == viewerId);
        vm.Form = form ?? new ReviewFormVm { Rating = vm.MyReview?.Rating ?? 0, Comment = vm.MyReview?.Comment };
        vm.Related = await RelatedAsync(viewerId, card.CategoryId, card.Id, 4);
        return vm;
    }
}
