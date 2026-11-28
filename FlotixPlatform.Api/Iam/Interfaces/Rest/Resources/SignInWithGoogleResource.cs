namespace FlotixPlatform.Api.Iam.Interfaces.Rest.Resources;

/// <summary>
///     REST resource carrying a Google OpenID Connect ID token.
/// </summary>
/// <param name="IdToken">The credential returned by Google Identity Services.</param>
public record SignInWithGoogleResource(string IdToken);
