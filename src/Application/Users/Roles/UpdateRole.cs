using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Users.Roles;

public sealed record UpdateRoleCommand(
    Guid RoleId,
    string Name,
    string Description
) : ICommand;

internal sealed class UpdateRoleCommandHandler(
    IIdentityService identityService) : ICommandHandler<UpdateRoleCommand>
{
    public async Task<Result> Handle(UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        var response = await identityService.GetRoleById(command.RoleId);

        if (response is null)
            {return Result.Failure(RoleErrors.NotFound(command.RoleId));}

        var role = response.Value;
        var result = await identityService.UpdateRole(command.RoleId, command.Name, command.Description);

        if (!result.IsSuccess)
        {
            return Result.Failure(RoleErrors.RoleNotUpdated(command.Name));
        }

        return Result.Success();
    }
}