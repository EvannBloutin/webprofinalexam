using System.Security.Cryptography;

namespace CampusLibrary.Services;

/// <summary>
/// Password hashing with PBKDF2-HMAC-SHA256 (built into .NET), a random 128-bit salt per password
/// and a constant-time comparison. Stored format: v1.iterations.salt.hash (Base64).
/// </summary>
public class PasswordService
{
    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int KeySize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"v1.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iterations)) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>Verified when the e-mail is unknown, so that the response time does not reveal whether an account exists.</summary>
    private string? _dummyHash;
    public string DummyHash => _dummyHash ??= Hash("not-a-real-password");
}
