namespace FlotixPlatform.Api.Iam.Application.Internal.OutboundServices;

/// <summary>
///     Verifies Google OpenID Connect ID tokens.
/// </summary>
public interface IGoogleTokenVerifier
{
    /// <summary>Whether a Google client id has been configured on the server.</summary>
    bool IsConfigured { get; }

    /// <summary>
    ///     Validates signature, issuer, audience, expiration and email verification of a Google ID token.
    /// </summary>
    /// <param name="idToken">The raw ID token received from the client.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The verified identity, or null when the token is invalid or Google is not configured.</returns>
    Task<GoogleUserInfo?> VerifyAsync(string idToken, CancellationToken cancellationToken);
}
