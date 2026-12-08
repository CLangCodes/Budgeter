using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Users.Roles;

public sealed record DeleteRoleCommand(Guid RoleId) : ICommand;
internal sealed class DeleteRoleCommandHandler(
    IIdentityService identityService)
    : ICommandHandler<DeleteRoleCommand>
{
    public async Task<Result> Handle(DeleteRoleCommand command, CancellationToken cancellationToken)
    {
        var response = await identityService.GetRoleById(command.RoleId);
        if (response is null)
            {return Result.Failure(RoleErrors.NotFound(command.RoleId));}
        
        var result = await identityService.DeleteRole(command.RoleId);
        if (!result.IsSuccess)
        {
            return Result.Failure(RoleErrors.RoleNotDeleted(command.RoleId));
        }

        return Result.Success();
    }
}