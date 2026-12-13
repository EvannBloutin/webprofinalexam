using System.Globalization;

namespace CampusLibrary.Helpers;

/// <summary>Small formatting helpers used by the Razor views.</summary>
public static class Fmt
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Date(DateOnly d) => d.ToString("d MMM yyyy", Inv);
    public static string Date(DateOnly? d) => d.HasValue ? Date(d.Value) : "";
    public static string Date(DateTime d) => d.ToLocalTime().ToString("d MMM yyyy", Inv);

    public static string Money(int amount) => "Rp " + amount.ToString("N0", Inv);

    /// <summary>Percentage (0-100) for CSS bars.</summary>
    public static string Pct(double value, double max) =>
        max <= 0 ? "0" : Math.Min(100.0, value * 100.0 / max).ToString("0.0", Inv);

    public static string Stars(double v) => Math.Clamp(v, 0, 5).ToString("0.00", Inv);
    public static string Rating(double v) => v.ToString("0.0", Inv);

    public static string Truncate(string? s, int n)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Length <= n ? s : s[..Math.Max(0, n - 1)].TrimEnd() + "\u2026";
    }

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var s = parts.Length == 1 ? parts[0][..1] : parts[0][..1] + parts[^1][..1];
        return s.ToUpperInvariant();
    }

    public static string Plural(int n, string singular, string? plural = null) =>
        n == 1 ? singular : plural ?? singular + "s";
}
