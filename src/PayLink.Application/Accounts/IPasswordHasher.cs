namespace PayLink.Application.Accounts;

/// <summary>Provides secure password hashing and verification without coupling Application to a specific library.</summary>
public interface IPasswordHasher
{
    string HashPassword(string password);

    bool VerifyPassword(string password, string passwordHash);
}
