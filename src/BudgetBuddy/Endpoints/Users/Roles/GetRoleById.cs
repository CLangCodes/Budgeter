using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Users.Roles;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using SharedKernel;

namespace BudgetBuddy.Endpoints.Roles;

internal sealed class GetRoleByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/roles/{roleId:Guid}", async (
        Guid roleId,
        IQueryHandler<GetRoleByIdQuery, GetRoleResult> handler,
        CancellationToken cancellationToken) =>
        {
            Result<GetRoleResult> result = await handler.Handle(
                new GetRoleByIdQuery(roleId), cancellationToken).ConfigureAwait(false);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.RolesRead)
        .WithTags(Tags.Roles)
        .Produces<GetRoleResult>()
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
