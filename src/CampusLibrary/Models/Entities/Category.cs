namespace CampusLibrary.Models.Entities;

/// <summary>A shelf of the library. A category that still holds books cannot be deleted.</summary>
public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Color { get; set; } = "#4C5BD4";

    public ICollection<Book> Books { get; set; } = new List<Book>();
}
