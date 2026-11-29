using FlotixPlatform.Api.DemoData.Application.Services;
using FlotixPlatform.Api.Iam.Application.CommandServices;
using FlotixPlatform.Api.Iam.Application.Internal.OutboundServices;
using FlotixPlatform.Api.Iam.Domain.Model;
using FlotixPlatform.Api.Iam.Domain.Model.Aggregates;
using FlotixPlatform.Api.Iam.Domain.Model.Commands;
using FlotixPlatform.Api.Iam.Domain.Model.Errors;
using FlotixPlatform.Api.Iam.Domain.Repositories;
using FlotixPlatform.Api.Shared.Application.Model;
using FlotixPlatform.Api.Shared.Domain.Repositories;

namespace FlotixPlatform.Api.Iam.Application.Internal.CommandServices;

/**
 * <summary>
 *     The user command service
 * </summary>
 * <remarks>
 *     This class is used to handle user commands
 * </remarks>
 */
public class UserCommandService(
    IUserRepository userRepository,
    ITokenService tokenService,
    IHashingService hashingService,
    IGoogleTokenVerifier googleTokenVerifier,
    IUnitOfWork unitOfWork,
    IDemoDataSeeder demoDataSeeder,
    ILogger<UserCommandService> logger)
    : IUserCommandService
{
    /**
     * <summary>
     *     Handle sign in command
     * </summary>
     * <param name="command">The sign in command</param>
     * <param name="cancellationToken">The cancellation token</param>
     * <returns>The authenticated user and the JWT token</returns>
     */
    public async Task<Result<(User user, string token)>> Handle(SignInCommand command,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.FindByUsernameAsync(command.Username, cancellationToken);

        if (user == null || !hashingService.VerifyPassword(command.Password, user.PasswordHash))
            return Result<(User user, string token)>.Failure(IamErrors.InvalidCredentials, IamError.InvalidCredentials);

        var token = tokenService.GenerateToken(user);

        return Result<(User user, string token)>.Success((user, token));
    }

    /**
     * <summary>
     *     Sign in (or register) with a verified Google account
     * </summary>
     * <remarks>
     *     Existing IAM accounts are linked by their verified Google email. New accounts get a
     *     random password hash so they cannot be authenticated with a password they never chose.
     * </remarks>
     * <param name="command">The command containing the Google ID token</param>
     * <param name="cancellationToken">The cancellation token</param>
     * <returns>The authenticated user, the JWT token and the verified Google identity</returns>
     */
    public async Task<Result<(User user, string token, GoogleUserInfo googleUser)>> Handle(
        SignInWithGoogleCommand command, CancellationToken cancellationToken)
    {
        if (!googleTokenVerifier.IsConfigured)
            return Result<(User user, string token, GoogleUserInfo googleUser)>.Failure(
                IamErrors.GoogleNotConfigured, IamError.GoogleNotConfigured);

        var googleUser = await googleTokenVerifier.VerifyAsync(command.IdToken, cancellationToken);
        if (googleUser is null)
            return Result<(User user, string token, GoogleUserInfo googleUser)>.Failure(
                IamErrors.InvalidGoogleToken, IamError.InvalidGoogleToken);

        var user = await userRepository.FindByUsernameAsync(googleUser.Email, cancellationToken);
        if (user is null)
        {
            var unavailablePassword = $"{Guid.NewGuid():N}{Guid.NewGuid():N}";
            user = new User(googleUser.Email, hashingService.HashPassword(unavailablePassword));
            await userRepository.AddAsync(user, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            await SeedDemoDataAsync(user, cancellationToken);
        }

        var token = tokenService.GenerateToken(user);
        return Result<(User user, string token, GoogleUserInfo googleUser)>.Success((user, token, googleUser));
    }

    /**
     * <summary>
     *     Handle sign up command
     * </summary>
     * <param name="command">The sign-up command</param>
     * <param name="cancellationToken">The cancellation token</param>
     * <returns>The created user result.</returns>
     */
    public async Task<Result<User>> Handle(SignUpCommand command, CancellationToken cancellationToken)
    {
        if (await userRepository.ExistsByUsernameAsync(command.Username, cancellationToken))
            return Result<User>.Failure(IamErrors.UsernameAlreadyTaken, IamError.UsernameAlreadyTaken);

        var hashedPassword = hashingService.HashPassword(command.Password);
        var user = new User(command.Username, hashedPassword);

        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
        await SeedDemoDataAsync(user, cancellationToken);
        return Result<User>.Success(user);
    }

    /**
     * <summary>
     *     Generate the demo fleet (about three months of history) of a new account
     * </summary>
     * <remarks>
     *     A failure is logged and never prevents the account from being created.
     * </remarks>
     * <param name="user">The created user</param>
     * <param name="cancellationToken">The cancellation token</param>
     */
    private async Task SeedDemoDataAsync(User user, CancellationToken cancellationToken)
    {
        try
        {
            await demoDataSeeder.SeedForUserAsync(user.Id.Value, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Demo data could not be generated for user {UserId}", user.Id.Value);
        }
    }
}