namespace FlotixPlatform.Api.Iam.Interfaces.Rest.Resources;

/// <summary>
///     Authenticated user returned by the Google sign-in endpoint. In addition to the standard
///     authentication payload it carries the verified Google profile data needed to create a
///     Flotix profile the first time the account signs in.
/// </summary>
/// <param name="Id">The IAM user id.</param>
/// <param name="Username">The normalized account email.</param>
/// <param name="Token">The Flotix JWT token.</param>
/// <param name="OwnerId">The owner UUID used by the fleet resources.</param>
/// <param name="Email">The verified Google email.</param>
/// <param name="FirstName">Suggested first name for a new Flotix profile.</param>
/// <param name="LastName">Suggested last name for a new Flotix profile.</param>
public record GoogleAuthenticatedUserResource(
    int Id,
    string Username,
    string Token,
    Guid OwnerId,
    string Email,
    string FirstName,
    string LastName);
