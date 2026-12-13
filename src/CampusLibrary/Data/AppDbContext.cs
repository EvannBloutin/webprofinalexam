using CampusLibrary.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusLibrary.Data;

/// <summary>Entity Framework Core context: 8 tables, 10 foreign keys, unique indexes and check constraints.</summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Category> Categories { get; set; } = null!;
    public DbSet<Book> Books { get; set; } = null!;
    public DbSet<Loan> Loans { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;
    public DbSet<Favorite> Favorites { get; set; } = null!;
    public DbSet<Reservation> Reservations { get; set; } = null!;
    public DbSet<Announcement> Announcements { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasMaxLength(255);
            e.Property(x => x.Color).HasMaxLength(7).IsRequired();
        });

        modelBuilder.Entity<Book>(e =>
        {
            e.HasIndex(x => x.Isbn).IsUnique();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Author).HasMaxLength(150).IsRequired();
            e.Property(x => x.Isbn).HasMaxLength(20).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.CoverUrl).HasMaxLength(500);
            e.HasOne(x => x.Category).WithMany(c => c.Books).HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Books_Copies",
                "CopiesTotal >= 0 AND CopiesAvailable >= 0 AND CopiesAvailable <= CopiesTotal"));
        });

        modelBuilder.Entity<Loan>(e =>
        {
            e.HasOne(x => x.User).WithMany(u => u.Loans).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Book).WithMany(b => b.Loans).HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Loans_Dates", "DueAt >= BorrowedAt AND Renewals >= 0"));
        });

        modelBuilder.Entity<Review>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
            e.Property(x => x.Comment).HasMaxLength(1000);
            e.HasOne(x => x.User).WithMany(u => u.Reviews).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Book).WithMany(b => b.Reviews).HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "Rating BETWEEN 1 AND 5"));
        });

        modelBuilder.Entity<Favorite>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
            e.HasOne(x => x.User).WithMany(u => u.Favorites).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Book).WithMany(b => b.Favorites).HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.HasOne(x => x.User).WithMany(u => u.Reservations).HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Book).WithMany(b => b.Reservations).HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Reservations_Status",
                "Status IN ('Waiting','Ready','Fulfilled','Cancelled')"));
        });

        modelBuilder.Entity<Announcement>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.Author).WithMany(u => u.Announcements).HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
