namespace CampusLibrary.Helpers;

public static class Roles
{
    public const string Librarian = "Librarian";
    public const string Member = "Member";
}

/// <summary>Business rules of the library, in one place.</summary>
public static class Rules
{
    public const int LoanDays = 14;
    public const int RenewDays = 7;
    public const int MaxRenewals = 2;
    public const int MaxActiveLoans = 3;
    public const int FinePerDay = 1000;   // Rp per late day
    public const int PageSize = 12;
}

public static class Clock
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);
}
