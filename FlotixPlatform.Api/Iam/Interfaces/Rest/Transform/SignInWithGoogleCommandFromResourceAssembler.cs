using FlotixPlatform.Api.Iam.Domain.Model.Commands;
using FlotixPlatform.Api.Iam.Interfaces.Rest.Resources;

namespace FlotixPlatform.Api.Iam.Interfaces.Rest.Transform;

/// <summary>
///     Converts a Google sign-in REST resource into its application command.
/// </summary>
public static class SignInWithGoogleCommandFromResourceAssembler
{
    public static SignInWithGoogleCommand ToCommandFromResource(SignInWithGoogleResource resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        return new SignInWithGoogleCommand(resource.IdToken);
    }
}
