namespace CampusLibrary.Helpers;

public class LibraryOptions
{
    /// <summary>When true, real book covers are loaded from Open Library (by ISBN) in the browser.</summary>
    public bool CoversOnline { get; set; } = true;
}
