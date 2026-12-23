using System.Security.Cryptography;
using System.Text;

namespace ProyectoCafe.Application.Web.Security;

public static class OrderTokens
{
    public static string GenerateQueryToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Base64UrlEncode(bytes);
    }

    public static string HashQueryToken(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool VerifyQueryToken(string token, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var computed = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        byte[] expected;
        try
        {
            expected = Convert.FromHexString(storedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        return expected.Length == computed.Length &&
               CryptographicOperations.FixedTimeEquals(computed, expected);
    }

    public static string GeneratePublicCode()
    {
        var bytes = RandomNumberGenerator.GetBytes(8);
        return "GRT-" + Convert.ToHexString(bytes);
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
