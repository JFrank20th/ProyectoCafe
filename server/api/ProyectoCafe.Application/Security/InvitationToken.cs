using System.Security.Cryptography;
using System.Text;

namespace ProyectoCafe.Application.Security;

public static class InvitationToken
{
    public const int ExpirationHours = 72;
    public const int TokenBytes = 32;

    public static (string Token, string TokenHash) Create()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenBytes);
        var token = Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        return (token, Hash(token));
    }

    public static string Hash(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
