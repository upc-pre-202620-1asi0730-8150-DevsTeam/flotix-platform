namespace FlotixPlatform.Api.Iam.Application.Internal.OutboundServices;

/// <summary>
///     Verified identity data extracted from a Google ID token.
/// </summary>
/// <param name="Subject">Google's stable account identifier (sub claim).</param>
/// <param name="Email">The verified, normalized email address.</param>
/// <param name="Name">Full name claim, when present.</param>
/// <param name="GivenName">First name claim, when present.</param>
/// <param name="FamilyName">Last name claim, when present.</param>
public record GoogleUserInfo(
    string Subject,
    string Email,
    string? Name,
    string? GivenName,
    string? FamilyName);
