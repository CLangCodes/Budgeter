using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Users.Roles;
public sealed record GetRolesQuery() : IQuery<GetRolesResponse>;
public sealed record GetRolesResponse(List<RoleResponse> Roles);
public sealed record GetCurrentUserRoleQuery : IQuery<GetRolesResponse>;

internal sealed class GetRolesQueryHandler(
    IIdentityService identityService)
    : IQueryHandler<GetRolesQuery, GetRolesResponse>
{
    public async Task<Result<GetRolesResponse>> Handle(
        GetRolesQuery query, 
        CancellationToken cancellationToken)
    {
        var result = await identityService.GetAllRoles();
        if (!result.IsSuccess)
        {
            return Result.Failure<GetRolesResponse>(result.Error);
        }

        return new GetRolesResponse(result.Value);
    }
}
