namespace PayLink.Application.Accounts;

/// <summary>Provides secure password hashing without coupling Application to a specific library.</summary>
public interface IPasswordHasher
{
    string HashPassword(string password);
}
