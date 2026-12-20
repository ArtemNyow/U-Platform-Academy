using System;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Data;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Services;

public sealed record AuthResult(bool Success, string Message, User? User = null);

public sealed class AuthService
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    private readonly AppDbContext _db;

    public AuthService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasAnyUserAsync(CancellationToken ct = default)
        => await _db.Users.AsNoTracking().AnyAsync(ct);

    public async Task<AuthResult> CreateInitialAdminAsync(
        string username,
        string? email,
        string password,
        CancellationToken ct = default)
    {
        if (await HasAnyUserAsync(ct))
            return new AuthResult(false, "Адміністратора вже створено.");

        var validationError = ValidateCredentials(username, password);
        if (validationError is not null)
            return new AuthResult(false, validationError);

        var normalizedUsername = username.Trim();
        var user = new User
        {
            Username = normalizedUsername,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            PasswordHash = HashPassword(password),
            Role = UserRole.Admin,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return new AuthResult(true, "Обліковий запис адміністратора створено.", user);
    }

    public async Task<AuthResult> RegisterAsync(
        string username,
        string? email,
        string password,
        CancellationToken ct = default)
    {
        var validationError = ValidateCredentials(username, password);
        if (validationError is not null)
            return new AuthResult(false, validationError);

        var normalizedUsername = username.Trim();
        var exists = await _db.Users
            .AsNoTracking()
            .AnyAsync(u => u.Username.ToLower() == normalizedUsername.ToLower(), ct);

        if (exists)
            return new AuthResult(false, "Користувач із таким логіном уже існує.");

        var user = new User
        {
            Username = normalizedUsername,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            PasswordHash = HashPassword(password),
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return new AuthResult(true, "Реєстрація успішна.", user);
    }

    public async Task<AuthResult> LoginAsync(
        string username,
        string password,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return new AuthResult(false, "Введіть логін і пароль.");

        var normalizedUsername = username.Trim();
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedUsername.ToLower(), ct);

        if (user is null || !VerifyPassword(password, user.PasswordHash))
            return new AuthResult(false, "Невірний логін або пароль.");

        return new AuthResult(true, "Вхід виконано.", user);
    }

    private static string? ValidateCredentials(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Trim().Length < 3)
            return "Логін має містити щонайменше 3 символи.";

        if (string.IsNullOrEmpty(password) || password.Length < 6)
            return "Пароль має містити щонайменше 6 символів.";

        return null;
    }

    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
            return false;

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expectedHash = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}