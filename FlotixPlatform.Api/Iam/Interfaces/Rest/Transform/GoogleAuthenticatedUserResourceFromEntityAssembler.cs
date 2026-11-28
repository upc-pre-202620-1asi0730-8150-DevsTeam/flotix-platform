using FlotixPlatform.Api.DemoData.Domain.Model.ValueObjects;
using FlotixPlatform.Api.Iam.Application.Internal.OutboundServices;
using FlotixPlatform.Api.Iam.Domain.Model.Aggregates;
using FlotixPlatform.Api.Iam.Interfaces.Rest.Resources;

namespace FlotixPlatform.Api.Iam.Interfaces.Rest.Transform;

/// <summary>
///     Converts the Google authentication result into the REST resource consumed by the frontend.
/// </summary>
public static class GoogleAuthenticatedUserResourceFromEntityAssembler
{
    public static GoogleAuthenticatedUserResource ToResourceFromEntity(
        User user,
        string token,
        GoogleUserInfo googleUser)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentNullException.ThrowIfNull(googleUser);

        var nameParts = (googleUser.Name ?? string.Empty)
            .Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var emailLocalPart = googleUser.Email.Split('@')[0];

        var firstName = FirstNonEmpty(googleUser.GivenName, nameParts.ElementAtOrDefault(0), emailLocalPart);
        var lastName = FirstNonEmpty(googleUser.FamilyName, nameParts.ElementAtOrDefault(1), "-");

        return new GoogleAuthenticatedUserResource(
            user.Id,
            user.Username,
            token,
            DemoDataOwner.ForUser(user.Id),
            googleUser.Email,
            Truncate(firstName, 50),
            Truncate(lastName, 50));
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? "-";

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
