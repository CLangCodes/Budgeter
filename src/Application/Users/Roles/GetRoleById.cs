using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.Users.Roles;

public sealed record GetRoleByIdQuery(Guid RoleId) : IQuery<GetRoleResult>;
public sealed record GetRoleResult(RoleResponse Role);

internal sealed class GetRoleByIdQueryHandler(
    IIdentityService identityService)
    : IQueryHandler<GetRoleByIdQuery, GetRoleResult>
{
    public async Task<Result<GetRoleResult>> Handle(GetRoleByIdQuery query, CancellationToken cancellationToken)
    {
        var result = await identityService.GetRoleById(query.RoleId);

        if (result is null)
        {
            return Result.Failure<GetRoleResult>(RoleErrors.NotFound(query.RoleId));
        }

        return new GetRoleResult(result.Value);
    }
}