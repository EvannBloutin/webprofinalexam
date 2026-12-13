namespace CampusLibrary.Services;

/// <summary>Outcome of a business operation: either success or a message that is shown to the user.</summary>
public record ServiceResult(bool Ok, string Message)
{
    public static ServiceResult Success(string message = "") => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}
