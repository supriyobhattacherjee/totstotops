namespace TotsToTops.Infrastructure.Auth;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TotsToTops.Application.Abstractions;
using TotsToTops.Domain.Entities;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "TotsToTops";
    public string Audience { get; set; } = "TotsToTops.StudentPortal";
    public string SecretKey { get; set; } = "CHANGE_ME_DEV_SECRET_KEY_AT_LEAST_32_BYTES_LONG!";
    public int ExpirationMinutes { get; set; } = 480;
}

/// <summary>Zero-dependency RFC 7519 HS256 JWT issuer and validator.</summary>
public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;
    private readonly byte[] _keyBytes;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        _keyBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
        if (_keyBytes.Length < 32)
            throw new InvalidOperationException("Jwt:SecretKey must be at least 32 bytes long.");
    }

    public AuthTokenResult CreateStudentToken(Student student)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(Math.Max(5, _options.ExpirationMinutes));

        var header = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "HS256", typ = "JWT" }));
        var payload = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object?>
        {
            ["iss"] = _options.Issuer,
            ["aud"] = _options.Audience,
            ["sub"] = student.Id.ToString(),
            ["preferred_username"] = student.Username,
            ["email"] = student.Email,
            ["name"] = student.FullName,
            ["role"] = "Student",
            ["must_change_password"] = student.MustChangePassword,
            ["onboarding_completed"] = student.OnboardingCompleted,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = expiresAt.ToUnixTimeSeconds()
        }));

        var signingInput = $"{header}.{payload}";
        var signature = ComputeSignature(signingInput);
        return new AuthTokenResult($"{signingInput}.{signature}", expiresAt);
    }

    public AuthenticatedStudentClaims? ValidateStudentToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var parts = token.Split('.');
        if (parts.Length != 3) return null;

        var signingInput = $"{parts[0]}.{parts[1]}";
        var expectedSignature = ComputeSignature(signingInput);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expectedSignature),
                Encoding.ASCII.GetBytes(parts[2])))
        {
            return null;
        }

        try
        {
            var payloadBytes = Base64UrlDecode(parts[1]);
            using var doc = JsonDocument.Parse(payloadBytes);
            var root = doc.RootElement;

            var exp = root.GetProperty("exp").GetInt64();
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= exp)
                return null;

            if (root.TryGetProperty("iss", out var iss) && iss.GetString() != _options.Issuer)
                return null;

            if (root.TryGetProperty("aud", out var aud) && aud.GetString() != _options.Audience)
                return null;

            if (!Guid.TryParse(root.GetProperty("sub").GetString(), out var studentId))
                return null;

            return new AuthenticatedStudentClaims(
                studentId,
                root.TryGetProperty("preferred_username", out var u) ? u.GetString() ?? string.Empty : string.Empty,
                root.TryGetProperty("email", out var e) ? e.GetString() ?? string.Empty : string.Empty,
                root.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty,
                root.TryGetProperty("must_change_password", out var mcp) && mcp.GetBoolean(),
                root.TryGetProperty("onboarding_completed", out var oc) && oc.GetBoolean());
        }
        catch
        {
            return null;
        }
    }

    private string ComputeSignature(string signingInput)
    {
        using var hmac = new HMACSHA256(_keyBytes);
        var hash = hmac.ComputeHash(Encoding.ASCII.GetBytes(signingInput));
        return Base64UrlEncode(hash);
    }

    private static string Base64UrlEncode(byte[] input) =>
        Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }
}
