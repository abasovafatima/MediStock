using System.Security.Cryptography;
using System.Text;

namespace MediStock;

internal static class AccountCredentials
{
    internal const int MinimumPasswordLength = 5;
    internal const int MaximumPasswordLength = 10;
    internal const int PasswordInputLimit = 256;
    internal const int MaximumUsernameLength = 64;
    internal const int PasswordIterations = 600_000;

    internal static bool IsValidUsername(string username)
        => username.Length is > 0 and <= MaximumUsernameLength && !username.Any(char.IsControl);

    internal static string? NewPasswordError(string password)
    {
        if (password.Length > PasswordInputLimit)
            return $"Şifre en fazla {MaximumPasswordLength} karakter olabilir.";
        int? length = PasswordLength(password);
        if (length is null)
            return "Şifre geçersiz karakter içeriyor.";
        if (length < MinimumPasswordLength)
            return $"Şifre en az {MinimumPasswordLength} karakter olmalı ({length} girildi).";
        if (length > MaximumPasswordLength)
            return $"Şifre en fazla {MaximumPasswordLength} karakter olmalı ({length} girildi).";

        return null;
    }

    internal static int? PasswordLength(string password)
        => NormalizePassword(password) is { } normalized ? normalized.EnumerateRunes().Count() : null;

    internal static byte[] HashPassword(string normalizedPassword, byte[] salt, int iterations)
        => Rfc2898DeriveBytes.Pbkdf2(normalizedPassword, salt, iterations, HashAlgorithmName.SHA256, 32);

    internal static string? NormalizePassword(string password)
    {
        try
        {
            return password.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    internal static (string Code, byte[] Hash) GenerateRecoveryCode()
    {
        byte[] secret = RandomNumberGenerator.GetBytes(16);
        string hex = Convert.ToHexString(secret);
        string code = $"{hex[..8]}-{hex[8..16]}-{hex[16..24]}-{hex[24..]}";
        return (code, SHA256.HashData(secret));
    }

    internal static bool MatchesRecoveryCode(string code, byte[] expectedHash)
    {
        string hex = string.Concat(code.Where(character => character != '-' && !char.IsWhiteSpace(character)));
        return hex.Length == 32 &&
            hex.All(char.IsAsciiHexDigit) &&
            CryptographicOperations.FixedTimeEquals(SHA256.HashData(Convert.FromHexString(hex)), expectedHash);
    }
}
