using System.Security.Cryptography;
using System.Text.Json;
using FlotixPlatform.Api.Iam.Application.Internal.OutboundServices;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FlotixPlatform.Api.Iam.Infrastructure.Google.Services;

/// <summary>
///     Validates Google ID tokens locally using Google's public signing keys. No Google secret is
///     needed for the Identity Services flow: the token audience is the frontend client id.
/// </summary>
/// <param name="httpClient">HTTP client used to retrieve and cache Google's JWKS document.</param>
/// <param name="cache">Cache for the public keys.</param>
/// <param name="settings">Google client id configuration.</param>
/// <param name="logger">Logger.</param>
public class GoogleTokenVerifier(
    HttpClient httpClient,
    IMemoryCache cache,
    IOptions<GoogleAuthSettings> settings,
    ILogger<GoogleTokenVerifier> logger) : IGoogleTokenVerifier
{
    private const string JwksCacheKey = "iam:google:jwks";
    private const string JwksUrl = "https://www.googleapis.com/oauth2/v3/certs";
    private static readonly string[] ValidIssuers = ["https://accounts.google.com", "accounts.google.com"];

    public bool IsConfigured => !string.IsNullOrWhiteSpace(settings.Value.ClientId);

    public async Task<GoogleUserInfo?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        var clientId = settings.Value.ClientId;
        if (string.IsNullOrWhiteSpace(clientId))
        {
            logger.LogWarning("Google sign-in was rejected because GOOGLE_CLIENT_ID is not configured.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(idToken)) return null;

        var signingKeys = await GetSigningKeysAsync(cancellationToken);
        if (signingKeys is not { Count: > 0 }) return null;

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = ValidIssuers,
            ValidateAudience = true,
            ValidAudiences = [clientId],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(5),
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = signingKeys
        };

        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(idToken, validationParameters);
        if (!validation.IsValid)
        {
            logger.LogInformation("A Google ID token was rejected: {Reason}", validation.Exception?.Message);
            return null;
        }

        if (validation.SecurityToken is not JsonWebToken token) return null;

        var subject = PayloadText(token, "sub");
        var email = PayloadText(token, "email");
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email)) return null;

        var emailVerified = token.TryGetPayloadValue<bool>("email_verified", out var verified) && verified;
        if (!emailVerified)
        {
            logger.LogInformation("A Google ID token with an unverified email was rejected.");
            return null;
        }

        return new GoogleUserInfo(
            subject,
            email.Trim().ToLowerInvariant(),
            PayloadText(token, "name"),
            PayloadText(token, "given_name"),
            PayloadText(token, "family_name"));
    }

    private async Task<IList<SecurityKey>?> GetSigningKeysAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue<IList<SecurityKey>>(JwksCacheKey, out var cached) && cached is { Count: > 0 })
            return cached;

        try
        {
            using var response = await httpClient.GetAsync(JwksUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var keys = new List<SecurityKey>();
            foreach (var element in document.RootElement.GetProperty("keys").EnumerateArray())
            {
                if (!element.TryGetProperty("kty", out var keyType) || keyType.GetString() != "RSA") continue;

                var modulus = element.GetProperty("n").GetString();
                var exponent = element.GetProperty("e").GetString();
                if (modulus is null || exponent is null) continue;

                var key = new RsaSecurityKey(new RSAParameters
                {
                    Modulus = DecodeBase64Url(modulus),
                    Exponent = DecodeBase64Url(exponent)
                });
                if (element.TryGetProperty("kid", out var keyId)) key.KeyId = keyId.GetString();
                keys.Add(key);
            }

            var lifetime = response.Headers.CacheControl?.MaxAge is { } maxAge && maxAge > TimeSpan.FromMinutes(5)
                ? maxAge
                : TimeSpan.FromHours(1);
            cache.Set(JwksCacheKey, keys, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = lifetime
            });

            return keys;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException)
        {
            logger.LogError(exception, "Google signing keys could not be retrieved.");
            return null;
        }
    }

    private static string? PayloadText(JsonWebToken token, string key) =>
        token.TryGetPayloadValue<string>(key, out var value) ? value : null;

    private static byte[] DecodeBase64Url(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            _ => string.Empty
        };
        return Convert.FromBase64String(padded);
    }
}
