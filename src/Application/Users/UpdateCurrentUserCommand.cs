using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Users;

/// <summary>Updates the caller's own profile. There is deliberately no user id parameter.</summary>
public sealed record UpdateCurrentUserCommand(
    string PhoneNumber,
    bool EnableNotifications) : ICommand<UserResponse>;

internal sealed class UpdateCurrentUserCommandHandler(
    IIdentityService identityService,
    IUserContext userContext) : ICommandHandler<UpdateCurrentUserCommand, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(
        UpdateCurrentUserCommand command,
        CancellationToken cancellationToken) =>
        await identityService.UpdateUser(
            userContext.UserId.ToString(),
            command.PhoneNumber,
            command.EnableNotifications);
}
