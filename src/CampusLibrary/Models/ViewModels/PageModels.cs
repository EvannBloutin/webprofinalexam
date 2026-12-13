using System.Net;

namespace CampusLibrary.Models.ViewModels;

public class BooksIndexVm
{
    public PageResult<BookCardVm> Result { get; set; } = new();
    public BookQuery Query { get; set; } = new();
    public List<(int Id, string Name)> Categories { get; set; } = new();
    public string Title { get; set; } = "Catalogue";

    public bool Filtered => !string.IsNullOrWhiteSpace(Query.Q) || Query.Category > 0 || Query.Available;
    public bool Touched => Filtered || !string.IsNullOrEmpty(Query.Sort);

    /// <summary>Query string that keeps the filters when the page number changes.</summary>
    public string QueryString =>
        $"q={Uri.EscapeDataString(Query.Q ?? "")}&category={Query.Category}&sort={Uri.EscapeDataString(Query.Sort ?? "")}" +
        (Query.Available ? "&available=true" : "");
}

public class LoansIndexVm
{
    public PageResult<LoanRowVm> Result { get; set; } = new();
    public string Status { get; set; } = "all";
    public bool ScopeAll { get; set; }
    public string ScopeQuery => ScopeAll ? "" : "&scope=mine";
}

public class ReservationsIndexVm
{
    public List<ReservationRowVm> Items { get; set; } = new();
    public bool ScopeAll { get; set; }
}

public class MembersIndexVm
{
    public PageResult<MemberRowVm> Result { get; set; } = new();
    public string? Q { get; set; }
}

public record PagerVm(int Page, int Pages, string Path, string Query);

public class ErrorVm
{
    public int Code { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
}
