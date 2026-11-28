using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Users;

/// <summary>
/// Ends the session that owns <paramref name="RefreshToken"/>. Only the caller's own tokens
/// are affected; an unknown or foreign token is a silent no-op so the endpoint can't be
/// used to probe for valid tokens.
/// </summary>
public sealed record LogoutCommand(string RefreshToken) : ICommand;

/// <summary>Ends every session belonging to the caller.</summary>
public sealed record LogoutAllCommand : ICommand;

internal sealed class LogoutCommandHandler(
    IIdentityService identityService,
    IUserContext userContext)
    : ICommandHandler<LogoutCommand>
{
    public Task<Result> Handle(LogoutCommand command, CancellationToken cancellationToken) =>
        identityService.RevokeRefreshToken(userContext.UserId, command.RefreshToken);
}

internal sealed class LogoutAllCommandHandler(
    IIdentityService identityService,
    IUserContext userContext)
    : ICommandHandler<LogoutAllCommand>
{
    public Task<Result> Handle(LogoutAllCommand command, CancellationToken cancellationToken) =>
        identityService.RevokeRefreshTokens(userContext.UserId);
}
