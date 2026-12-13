namespace CampusLibrary.Models.Entities;

public enum ReservationStatus
{
    Waiting,
    Ready,
    Fulfilled,
    Cancelled
}

/// <summary>A place in the queue for a book that has no free copy.</summary>
public class Reservation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public ReservationStatus Status { get; set; } = ReservationStatus.Waiting;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
