using PayLink.Infrastructure.Accounts;

namespace PayLink.Tests;

public class Pbkdf2PasswordHasherTests
{
    [Fact]
    public void HashPassword_ShouldReturnPbkdf2EncodedHash()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.HashPassword("Correct-Horse-Battery-Staple");

        Assert.StartsWith("pbkdf2-sha256$210000$", hash);
        Assert.DoesNotContain("Correct-Horse-Battery-Staple", hash);
        Assert.Equal(4, hash.Split('$').Length);
    }

    [Fact]
    public void HashPassword_ShouldUseUniqueSaltForSamePassword()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var firstHash = hasher.HashPassword("same-password");
        var secondHash = hasher.HashPassword("same-password");

        Assert.NotEqual(firstHash, secondHash);
    }

    [Fact]
    public void HashPassword_ShouldRejectEmptyPassword()
    {
        var hasher = new Pbkdf2PasswordHasher();

        Assert.Throws<ArgumentException>(() => hasher.HashPassword(" "));
    }
}
