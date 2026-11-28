namespace FlotixPlatform.Api.Iam.Domain.Model.Commands;

/// <summary>
///     Command to sign in or sign up using a Google ID token.
/// </summary>
/// <param name="IdToken">The OpenID Connect ID token issued by Google for the signed-in account.</param>
public record SignInWithGoogleCommand(string IdToken);
