namespace FlotixPlatform.Api.Iam.Infrastructure.Google;

/// <summary>
///     Google Identity Services settings. The client id must match the one configured in the frontend
///     because it is the expected audience (aud claim) of the ID token.
/// </summary>
public class GoogleAuthSettings
{
    public string ClientId { get; set; } = string.Empty;
}
