using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Users.Roles;

public sealed record CreateRoleCommand(
    string Name,
    string Description) : ICommand<Guid>;

internal sealed class CreateRoleCommandHandler(
    IIdentityService identityService
) : ICommandHandler<CreateRoleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        var response = await identityService.CreateRole(command.Name, command.Description);
        if (response is null)
        {
            return Result.Failure<Guid>(RoleErrors.RoleNotCreated(command.Name));
        }
        return response;
    }
}