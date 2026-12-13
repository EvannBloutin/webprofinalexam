using CampusLibrary.Helpers;
using CampusLibrary.Models.Entities;
using CampusLibrary.Services;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Data;

/// <summary>Fills an empty database with demo data (runs once, on the first start).</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, PasswordService passwords)
    {
        if (await db.Users.AnyAsync()) return;

        // ---- accounts (password for all of them: "password") ---------------------------------------------------
        var hash = passwords.Hash("password");
        var users = new Dictionary<string, User>
        {
            ["admin"] = new() { Name = "Rina Hartono", Email = "admin@library.test", PasswordHash = hash, IsAdmin = true },
            ["demo"] = new() { Name = "Demo Member", Email = "member@library.test", PasswordHash = hash },
            ["evann"] = new() { Name = "Evann Bloutin", Email = "evann@library.test", PasswordHash = hash },
            ["sari"] = new() { Name = "Sari Wijaya", Email = "sari@library.test", PasswordHash = hash },
            ["budi"] = new() { Name = "Budi Santoso", Email = "budi@library.test", PasswordHash = hash },
        };
        db.Users.AddRange(users.Values);

        // ---- categories ----------------------------------------------------------------------------------------
        var cats = new Dictionary<string, Category>
        {
            ["cs"] = new() { Name = "Computer Science", Description = "Programming, algorithms and software engineering.", Color = "#4C5BD4" },
            ["ai"] = new() { Name = "Artificial Intelligence", Description = "Machine learning, search and intelligent agents.", Color = "#7A4BA8" },
            ["sci"] = new() { Name = "Science", Description = "Physics, chemistry, biology and mathematics.", Color = "#1F8A8A" },
            ["fic"] = new() { Name = "Fiction", Description = "Novels and short stories.", Color = "#D6456F" },
            ["his"] = new() { Name = "History", Description = "World and regional history.", Color = "#D98E1F" },
            ["phi"] = new() { Name = "Philosophy", Description = "Ideas on how to think and how to live.", Color = "#3E8E4F" },
        };
        db.Categories.AddRange(cats.Values);
        await db.SaveChangesAsync();

        // ---- books ---------------------------------------------------------------------------------------------
        var books = new Dictionary<string, Book>();
        var created = DateTime.UtcNow.AddDays(-30);
        void AddBook(string key, string cat, string title, string author, string isbn, int year, int copies, string desc)
        {
            created = created.AddMinutes(10);   // a stable "recently added" order
            books[key] = new Book
            {
                CategoryId = cats[cat].Id, Title = title, Author = author, Isbn = isbn, PublishedYear = year,
                CopiesTotal = copies, CopiesAvailable = copies, Description = desc, CreatedAt = created
            };
        }
        AddBook("clean", "cs", "Clean Code", "Robert C. Martin", "9780132350884", 2008, 3, "A practical guide to writing code that other people can read, change and trust, with many before-and-after examples.");
        AddBook("pragmatic", "cs", "The Pragmatic Programmer", "Andrew Hunt, David Thomas", "9780135957059", 2019, 2, "Short, memorable lessons on craft, tooling and attitude for working developers.");
        AddBook("clrs", "cs", "Introduction to Algorithms", "Thomas H. Cormen et al.", "9780262046305", 2022, 3, "The standard university reference on algorithms, from sorting and graphs to dynamic programming.");
        AddBook("ddia", "cs", "Designing Data-Intensive Applications", "Martin Kleppmann", "9781449373320", 2017, 2, "How databases, queues and distributed systems really work, and the trade-offs behind them.");
        AddBook("refactoring", "cs", "Refactoring", "Martin Fowler", "9780134757599", 2018, 2, "A catalogue of small, safe changes that improve the design of existing code.");
        AddBook("aima", "ai", "Artificial Intelligence: A Modern Approach", "Stuart Russell, Peter Norvig", "9780134610993", 2020, 4, "The most widely used textbook on AI: agents, search, logic, probability and learning.");
        AddBook("dl", "ai", "Deep Learning", "Ian Goodfellow et al.", "9780262035613", 2016, 2, "The mathematics and practice of deep neural networks, written by pioneers of the field.");
        AddBook("prml", "ai", "Pattern Recognition and Machine Learning", "Christopher M. Bishop", "9780387310732", 2006, 1, "A rigorous Bayesian introduction to machine learning. Only one copy, so it is popular.");
        AddBook("time", "sci", "A Brief History of Time", "Stephen Hawking", "9780553380163", 1988, 2, "From the Big Bang to black holes, explained for curious readers without the equations.");
        AddBook("cosmos", "sci", "Cosmos", "Carl Sagan", "9780345539434", 1980, 2, "A journey through the universe and through the history of how we came to understand it.");
        AddBook("gene", "sci", "The Selfish Gene", "Richard Dawkins", "9780198788607", 1976, 2, "Evolution seen from the point of view of genes, and the origin of the idea of the meme.");
        AddBook("1984", "fic", "1984", "George Orwell", "9780451524935", 1949, 3, "A classic dystopia about surveillance, propaganda and the fragility of truth.");
        AddBook("bumi", "fic", "Bumi Manusia", "Pramoedya Ananta Toer", "9789799731234", 1980, 2, "The first novel of the Buru Quartet, set in colonial Java at the start of the twentieth century.");
        AddBook("laskar", "fic", "Laskar Pelangi", "Andrea Hirata", "9789793062792", 2005, 3, "The story of ten children and their teachers in a poor village school on Belitung island.");
        AddBook("hobbit", "fic", "The Hobbit", "J.R.R. Tolkien", "9780547928227", 1937, 2, "Bilbo Baggins leaves his quiet home for a quest involving dwarves, a dragon and a ring.");
        AddBook("sapiens", "his", "Sapiens", "Yuval Noah Harari", "9780062316097", 2015, 2, "A sweeping history of humankind from the Stone Age to the present.");
        AddBook("ggs", "his", "Guns, Germs, and Steel", "Jared Diamond", "9780393317558", 1997, 2, "Why some societies became powerful before others: geography, crops, animals and disease.");
        AddBook("sejarah", "his", "Sejarah Indonesia Modern", "M. C. Ricklefs", "9789793062310", 2008, 1, "A history of Indonesia from around 1200 to the 2000s.");
        AddBook("meditations", "phi", "Meditations", "Marcus Aurelius", "9780812968255", 2002, 2, "Private notes of a Roman emperor on discipline, duty and keeping calm.");
        db.Books.AddRange(books.Values);
        await db.SaveChangesAsync();

        // ---- loans (user, book, borrowed N days ago, returned N days ago or -1 when still out) -------------------
        var today = Clock.Today;
        void AddLoan(string user, string book, int borrowedDaysAgo, int returnedDaysAgo)
        {
            var borrowed = today.AddDays(-borrowedDaysAgo);
            db.Loans.Add(new Loan
            {
                UserId = users[user].Id, BookId = books[book].Id, BorrowedAt = borrowed, DueAt = borrowed.AddDays(Rules.LoanDays),
                ReturnedAt = returnedDaysAgo < 0 ? null : today.AddDays(-returnedDaysAgo)
            });
            if (returnedDaysAgo < 0) books[book].CopiesAvailable -= 1;
        }
        AddLoan("evann", "clean", 40, 30); AddLoan("evann", "1984", 35, 24); AddLoan("evann", "dl", 5, -1); AddLoan("evann", "time", 9, -1);
        AddLoan("demo", "sapiens", 17, -1); AddLoan("demo", "refactoring", 60, 50); AddLoan("demo", "ddia", 100, 88);
        AddLoan("sari", "clean", 2, -1); AddLoan("sari", "pragmatic", 11, -1); AddLoan("sari", "aima", 75, 64); AddLoan("sari", "cosmos", 120, 110);
        AddLoan("budi", "prml", 4, -1); AddLoan("budi", "hobbit", 150, 140); AddLoan("budi", "laskar", 45, 36); AddLoan("budi", "gene", 20, 8);
        AddLoan("demo", "1984", 90, 80); AddLoan("evann", "clrs", 130, 118); AddLoan("sari", "1984", 52, 41);

        db.Reservations.Add(new Reservation { UserId = users["demo"].Id, BookId = books["prml"].Id, Status = ReservationStatus.Waiting });

        // ---- reviews, favorites, announcements -----------------------------------------------------------------
        void AddReview(string user, string book, int rating, string? comment) =>
            db.Reviews.Add(new Review { UserId = users[user].Id, BookId = books[book].Id, Rating = rating, Comment = comment });
        AddReview("evann", "clean", 4, "Changed how I name things. A few chapters feel dated, but the core ideas hold up.");
        AddReview("sari", "clean", 5, "Every developer should read this once.");
        AddReview("demo", "sapiens", 4, "Easy to read and full of ideas to argue about.");
        AddReview("evann", "1984", 5, "Still scary, still relevant.");
        AddReview("budi", "laskar", 5, "I read it in two evenings. Beautiful.");
        AddReview("sari", "aima", 5, "The reference for our AI course.");
        AddReview("demo", "ddia", 4, "Dense but worth it.");
        AddReview("evann", "time", 4, null);
        AddReview("budi", "hobbit", 5, "A perfect first fantasy novel.");

        void AddFav(string user, string book) => db.Favorites.Add(new Favorite { UserId = users[user].Id, BookId = books[book].Id });
        AddFav("evann", "dl"); AddFav("evann", "aima"); AddFav("evann", "ddia"); AddFav("evann", "meditations");
        AddFav("demo", "sapiens"); AddFav("sari", "cosmos");

        db.Announcements.Add(new Announcement
        {
            AuthorId = users["admin"].Id, Pinned = true, Title = "Extended opening hours during exam weeks",
            Body = "The library stays open until 22:00 from Monday to Friday during exam weeks. Quiet study rooms can be reserved at the front desk."
        });
        db.Announcements.Add(new Announcement
        {
            AuthorId = users["admin"].Id, Title = "New shelf: data engineering",
            Body = "Designing Data-Intensive Applications and Refactoring have joined the catalogue. Reserve a copy if all of them are on loan."
        });
        await db.SaveChangesAsync();
    }
}
