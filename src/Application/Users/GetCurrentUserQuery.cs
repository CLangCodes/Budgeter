using Application.Abstractions.Authentication;
using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Users;

/// <summary>Returns the profile of the caller. There is deliberately no user id parameter.</summary>
public sealed record GetCurrentUserQuery : IQuery<UserResponse>;

internal sealed class GetCurrentUserQueryHandler(
    IIdentityService identityService,
    IUserContext userContext)
    : IQueryHandler<GetCurrentUserQuery, UserResponse>
{
    public async Task<Result<UserResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken) =>
        await identityService.GetUserById(userContext.UserId.ToString());
}
