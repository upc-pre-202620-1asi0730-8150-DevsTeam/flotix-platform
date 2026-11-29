using System.Net.Mime;
using FlotixPlatform.Api.Iam.Application.CommandServices;
using FlotixPlatform.Api.Iam.Infrastructure.Pipeline.Middleware.Attributes;
using FlotixPlatform.Api.Iam.Interfaces.Rest.Resources;
using FlotixPlatform.Api.Iam.Interfaces.Rest.Transform;
using FlotixPlatform.Api.Resources.Errors;
using FlotixPlatform.Api.Shared.Interfaces.Rest.ProblemDetails;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace FlotixPlatform.Api.Iam.Interfaces.Rest;

[Authorize]
[ApiController]
[Route("api/v1/[controller]")]
[Produces(MediaTypeNames.Application.Json)]
[Tags("Available Authentication and Token endpoints")]
public class TokensController(
    IUserCommandService userCommandService,
    IStringLocalizer<ErrorMessages> errorLocalizer,
    ProblemDetailsFactory problemDetailsFactory)
    : ControllerBase
{
    /**
     * <summary>
     *     Create token endpoint. Authenticates credentials and issues a JWT token.
     * </summary>
     * <param name="signInResource">The sign-in credentials containing username and password.</param>
     * <param name="cancellationToken">The cancellation token.</param>
     * <returns>The authenticated user resource, including a JWT token.</returns>
     */
    [HttpPost]
    [AllowAnonymous]
    [EndpointSummary("Create authentication token")]
    [EndpointDescription("Authenticates user credentials and issues a JWT bearer token")]
    [ProducesResponseType(typeof(AuthenticatedUserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateToken([FromBody] SignInResource signInResource,
        CancellationToken cancellationToken)
    {
        var signInCommand = SignInCommandFromResourceAssembler.ToCommandFromResource(signInResource);
        var result = await userCommandService.Handle(signInCommand, cancellationToken);

        return IamActionResultAssembler.ToActionResultFromSignInResult(
            this,
            result,
            errorLocalizer,
            problemDetailsFactory,
            userAndToken =>
                Ok(AuthenticatedUserResourceFromEntityAssembler.ToResourceFromEntity(userAndToken.user,
                    userAndToken.token))
        );
    }

    /**
     * <summary>
     *     Sign in or register with a Google account.
     * </summary>
     * <param name="resource">The Google ID token issued by Google Identity Services.</param>
     * <param name="cancellationToken">The cancellation token.</param>
     * <returns>The authenticated user resource, including a Flotix JWT token and Google profile data.</returns>
     */
    [HttpPost("google")]
    [AllowAnonymous]
    [EndpointSummary("Sign in or register with Google")]
    [EndpointDescription("Verifies a Google ID token, links or creates the IAM user and issues a Flotix JWT")]
    [ProducesResponseType(typeof(GoogleAuthenticatedUserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SignInWithGoogle([FromBody] SignInWithGoogleResource resource,
        CancellationToken cancellationToken)
    {
        var command = SignInWithGoogleCommandFromResourceAssembler.ToCommandFromResource(resource);
        var result = await userCommandService.Handle(command, cancellationToken);

        return IamActionResultAssembler.ToActionResultFromGoogleSignInResult(
            this,
            result,
            errorLocalizer,
            problemDetailsFactory,
            authentication => Ok(GoogleAuthenticatedUserResourceFromEntityAssembler.ToResourceFromEntity(
                authentication.user, authentication.token, authentication.googleUser))
        );
    }
}
