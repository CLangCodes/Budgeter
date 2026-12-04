using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Users.Roles;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using SharedKernel;

namespace BudgetBuddy.Endpoints.Users.Roles;

internal sealed class GetRolesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/roles", async (
        IQueryHandler<GetRolesQuery, GetRolesResponse> handler,
        CancellationToken cancellationToken) =>
        {
                Result<GetRolesResponse> result = await handler.Handle(
                new GetRolesQuery(), cancellationToken).ConfigureAwait(false);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.RolesRead)
        .WithTags(Tags.Roles)
        .Produces<GetRolesResponse>()
        .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
