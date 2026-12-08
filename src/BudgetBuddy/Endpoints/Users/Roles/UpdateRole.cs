using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;
using Application.Users.Roles;

namespace BudgetBuddy.Endpoints.Users.Roles;

internal sealed class UpdateRoleEndpoint : IEndpoint
{
    internal sealed record UpdateRoleRequest(
        string Name,
        string Description);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/v1/roles/{roleId:Guid}", async (
        Guid roleId,
        [FromBody]
        UpdateRoleRequest request,
        ICommandHandler<UpdateRoleCommand> handler,
        CancellationToken cancellationToken) =>
        {
            Result result = await handler.Handle(
                new UpdateRoleCommand(
                    roleId,
                    request.Name,
                    request.Description
                ),
                cancellationToken).ConfigureAwait(false);
            return result.Match(Results.NoContent, CustomResults.Problem);
        })
        .HasPermission(Permissions.RolesUpdate)
        .WithTags(Tags.Roles)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
