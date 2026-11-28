using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Users;
using SharedKernel;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;

namespace BudgetBuddy.Endpoints.Users;

internal sealed class GetCurrentUser : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/users/me", async (
            IQueryHandler<GetCurrentUserQuery, UserResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<UserResponse> result = await handler.Handle(new GetCurrentUserQuery(), cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.UsersRead)
        .Produces<UserResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .WithTags(Tags.Users);
    }
}
