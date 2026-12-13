using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Services;

/// <summary>
/// Business rules that change state: borrow, return, renew, reserve. Every operation runs in a database
/// transaction. The "last copy" race is closed with an optimistic concurrency token on Book.CopiesAvailable.
/// </summary>
public class CirculationService
{
    private readonly AppDbContext _db;
    private readonly CatalogService _catalog;

    public CirculationService(AppDbContext db, CatalogService catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    private const string RaceMessage = "Someone else changed this book at the same moment. Please try again.";

    public async Task<ServiceResult> BorrowAsync(int userId, int bookId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == bookId);
            if (book == null) return ServiceResult.Fail("This book does not exist.");

            var free = await _catalog.FreeCopiesForAsync(bookId, userId, book.CopiesAvailable);
            if (book.CopiesAvailable <= 0)
                return ServiceResult.Fail("No copy is available right now. You can reserve this book instead.");
            if (free <= 0)
                return ServiceResult.Fail("The remaining copy is held for a member who reserved it. You can join the queue instead.");
            if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.BookId == bookId && l.ReturnedAt == null))
                return ServiceResult.Fail("You already have this book on loan.");
            if (await _db.Loans.CountAsync(l => l.UserId == userId && l.ReturnedAt == null) >= Rules.MaxActiveLoans)
                return ServiceResult.Fail($"You can have at most {Rules.MaxActiveLoans} active loans. Return a book first.");

            var today = Clock.Today;
            _db.Loans.Add(new Loan { UserId = userId, BookId = bookId, BorrowedAt = today, DueAt = today.AddDays(Rules.LoanDays) });
            book.CopiesAvailable -= 1;

            var mine = await _db.Reservations.Where(r => r.UserId == userId && r.BookId == bookId &&
                (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready)).ToListAsync();
            foreach (var r in mine) r.Status = ReservationStatus.Fulfilled;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult.Success($"Book borrowed. Please return it within {Rules.LoanDays} days.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(RaceMessage);
        }
    }

    public async Task<ServiceResult> ReturnAsync(int loanId, int actorId, bool actorIsLibrarian)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var loan = await _db.Loans.FirstOrDefaultAsync(l => l.Id == loanId);
            if (loan == null) return ServiceResult.Fail("This loan does not exist.");
            if (loan.UserId != actorId && !actorIsLibrarian) return ServiceResult.Fail("You can only return your own loans.");
            if (loan.ReturnedAt != null) return ServiceResult.Fail("This book has already been returned.");

            var book = await _db.Books.FirstAsync(b => b.Id == loan.BookId);
            loan.ReturnedAt = Clock.Today;
            book.CopiesAvailable += 1;
            await _db.SaveChangesAsync();

            await RebalanceQueueAsync(book.Id);
            await tx.CommitAsync();
            return ServiceResult.Success("Book returned. Thank you!");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(RaceMessage);
        }
    }

    public async Task<ServiceResult> RenewAsync(int loanId, int actorId, bool actorIsLibrarian)
    {
        var loan = await _db.Loans.FirstOrDefaultAsync(l => l.Id == loanId);
        if (loan == null) return ServiceResult.Fail("This loan does not exist.");
        if (loan.UserId != actorId && !actorIsLibrarian) return ServiceResult.Fail("You can only renew your own loans.");
        if (loan.ReturnedAt != null) return ServiceResult.Fail("This book has already been returned.");
        if (loan.DueAt < Clock.Today) return ServiceResult.Fail("An overdue loan cannot be renewed. Please return the book.");
        if (loan.Renewals >= Rules.MaxRenewals) return ServiceResult.Fail($"This loan has already been renewed {Rules.MaxRenewals} times.");
        if (await _db.Reservations.AnyAsync(r => r.BookId == loan.BookId && r.UserId != loan.UserId &&
                (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready)))
            return ServiceResult.Fail("Another member has reserved this book, so it cannot be renewed.");

        loan.DueAt = loan.DueAt.AddDays(Rules.RenewDays);
        loan.Renewals += 1;
        await _db.SaveChangesAsync();
        return ServiceResult.Success($"Loan renewed for {Rules.RenewDays} more days.");
    }

    /// <summary>Librarian only. Removes a loan record; if the book was still out, the copy goes back on the shelf.</summary>
    public async Task<ServiceResult> DeleteLoanAsync(int loanId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var loan = await _db.Loans.FirstOrDefaultAsync(l => l.Id == loanId);
            if (loan == null) return ServiceResult.Fail("This loan does not exist.");
            var wasOut = loan.ReturnedAt == null;
            var bookId = loan.BookId;
            if (wasOut)
            {
                var book = await _db.Books.FirstAsync(b => b.Id == bookId);
                book.CopiesAvailable += 1;
            }
            _db.Loans.Remove(loan);
            await _db.SaveChangesAsync();
            if (wasOut) await RebalanceQueueAsync(bookId);
            await tx.CommitAsync();
            return ServiceResult.Success("Loan record deleted.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(RaceMessage);
        }
    }

    public async Task<ServiceResult> ReserveAsync(int userId, int bookId)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return ServiceResult.Fail("This book does not exist.");
        var free = await _catalog.FreeCopiesForAsync(bookId, userId, book.CopiesAvailable);
        if (free > 0) return ServiceResult.Fail("A copy is available right now: you can borrow it instead of reserving it.");
        if (await _db.Loans.AnyAsync(l => l.UserId == userId && l.BookId == bookId && l.ReturnedAt == null))
            return ServiceResult.Fail("You already have this book on loan.");
        if (await _db.Reservations.AnyAsync(r => r.UserId == userId && r.BookId == bookId &&
                (r.Status == ReservationStatus.Waiting || r.Status == ReservationStatus.Ready)))
            return ServiceResult.Fail("You are already in the queue for this book.");

        _db.Reservations.Add(new Reservation { UserId = userId, BookId = bookId, Status = ReservationStatus.Waiting });
        await _db.SaveChangesAsync();
        return ServiceResult.Success("You joined the queue. We will mark the book as ready when a copy is returned.");
    }

    public async Task<ServiceResult> CancelReservationAsync(int reservationId, int actorId, bool actorIsLibrarian)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == reservationId);
        if (r == null) return ServiceResult.Fail("This reservation does not exist.");
        if (r.UserId != actorId && !actorIsLibrarian) return ServiceResult.Fail("You can only cancel your own reservations.");
        if (r.Status != ReservationStatus.Waiting && r.Status != ReservationStatus.Ready)
            return ServiceResult.Fail("This reservation is already closed.");

        var wasReady = r.Status == ReservationStatus.Ready;
        r.Status = ReservationStatus.Cancelled;
        await _db.SaveChangesAsync();
        if (wasReady) await RebalanceQueueAsync(r.BookId);
        await tx.CommitAsync();
        return ServiceResult.Success("Reservation cancelled.");
    }

    /// <summary>
    /// Keeps the queue consistent: every free copy that is not already held (READY) is given to the oldest
    /// WAITING reservation. Called after a return, a cancelled hold, a deleted loan or a change of copies.
    /// </summary>
    public async Task RebalanceQueueAsync(int bookId)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return;
        var ready = await _db.Reservations.CountAsync(r => r.BookId == bookId && r.Status == ReservationStatus.Ready);
        var toPromote = book.CopiesAvailable - ready;
        if (toPromote <= 0) return;

        var waiting = await _db.Reservations.Where(r => r.BookId == bookId && r.Status == ReservationStatus.Waiting)
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).Take(toPromote).ToListAsync();
        foreach (var r in waiting) r.Status = ReservationStatus.Ready;
        if (waiting.Count > 0) await _db.SaveChangesAsync();
    }
}
