using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using PayLink.Application.Accounts;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Security;

public sealed class JwtTokenService : ITokenService
{
    private const string DefaultDevKey = "PayLink-Local-Dev-Jwt-Signing-Key-2026-Minimum32Bytes!";

    private readonly string _issuer;
    private readonly string _audience;
    private readonly byte[] _signingKeyBytes;
    private readonly int _expiryMinutes;

    public JwtTokenService(IConfiguration configuration)
    {
        _issuer = configuration["Jwt:Issuer"] ?? "PayLink";
        _audience = configuration["Jwt:Audience"] ?? "PayLink.Clients";

        var key = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            key = DefaultDevKey;

        _signingKeyBytes = Encoding.UTF8.GetBytes(key);
        _expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var mins) && mins > 0
            ? mins
            : 60;
    }

    public AuthTokenResult GenerateToken(User user, Guid? walletId)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_expiryMinutes);

        var headerJson = JsonSerializer.Serialize(new { alg = "HS256", typ = "JWT" });
        var payload = new Dictionary<string, object?>
        {
            ["sub"] = user.Id.ToString(),
            ["email"] = user.Email,
            ["name"] = user.FullName,
            ["role"] = user.Role.ToString(),
            ["verification_level"] = user.VerificationLevel.ToString(),
            ["wallet_id"] = walletId?.ToString(),
            ["iss"] = _issuer,
            ["aud"] = _audience,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = expiresAt.ToUnixTimeSeconds()
        };
        var payloadJson = JsonSerializer.Serialize(payload);

        var encodedHeader = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = $"{encodedHeader}.{encodedPayload}";
        var signature = ComputeHmacSha256(signingInput);

        return new AuthTokenResult($"{signingInput}.{Base64UrlEncode(signature)}", expiresAt);
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var parts = token.Split('.');
        if (parts.Length != 3)
            return null;

        var signingInput = $"{parts[0]}.{parts[1]}";
        byte[] actualSignature;
        try
        {
            actualSignature = Base64UrlDecode(parts[2]);
        }
        catch (FormatException)
        {
            return null;
        }

        var expectedSignature = ComputeHmacSha256(signingInput);
        if (!CryptographicOperations.FixedTimeEquals(actualSignature, expectedSignature))
            return null;

        try
        {
            var payloadBytes = Base64UrlDecode(parts[1]);
            using var doc = JsonDocument.Parse(payloadBytes);
            var root = doc.RootElement;

            if (!TryGetString(root, "iss", out var issuer) || issuer != _issuer)
                return null;
            if (!TryGetString(root, "aud", out var audience) || audience != _audience)
                return null;
            if (!root.TryGetProperty("exp", out var expProp) || !expProp.TryGetInt64(out var expUnix))
                return null;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= expUnix)
                return null;

            if (!TryGetString(root, "sub", out var userId) || string.IsNullOrWhiteSpace(userId))
                return null;
            if (!TryGetString(root, "role", out var role) || string.IsNullOrWhiteSpace(role))
                return null;

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId),
                new("sub", userId),
                new(ClaimTypes.Role, role),
                new("role", role)
            };

            if (TryGetString(root, "email", out var email))
                claims.Add(new Claim(ClaimTypes.Email, email));
            if (TryGetString(root, "name", out var name))
                claims.Add(new Claim(ClaimTypes.Name, name));
            if (TryGetString(root, "verification_level", out var verification))
                claims.Add(new Claim("verification_level", verification));
            if (TryGetString(root, "wallet_id", out var walletId))
                claims.Add(new Claim("wallet_id", walletId));

            var identity = new ClaimsIdentity(claims, "Bearer");
            return new ClaimsPrincipal(identity);
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            return null;
        }
    }

    private byte[] ComputeHmacSha256(string input)
    {
        using var hmac = new HMACSHA256(_signingKeyBytes);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(input));
    }

    private static bool TryGetString(JsonElement root, string name, out string value)
    {
        value = string.Empty;
        if (!root.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.String)
            return false;
        value = prop.GetString() ?? string.Empty;
        return true;
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
        }

        return Convert.FromBase64String(padded);
    }
}
