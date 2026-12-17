using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Users.Roles;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using SharedKernel;

namespace BudgetBuddy.Endpoints.Roles;

internal sealed class DeleteRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/v1/roles/{roleId:Guid}", async (
        Guid roleId,
        ICommandHandler<DeleteRoleCommand> handler, 
        CancellationToken cancellationToken) =>
        {
            Result result = await handler.Handle(
                new DeleteRoleCommand(roleId), 
                cancellationToken).ConfigureAwait(false);
            return result.Match(Results.NoContent, CustomResults.Problem);
        })
        .HasPermission(Permissions.RolesDelete)
        .WithTags(Tags.Roles)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}