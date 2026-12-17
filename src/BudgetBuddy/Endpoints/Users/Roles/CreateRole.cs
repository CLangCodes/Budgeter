using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using SharedKernel;
using Application.Users.Roles;

namespace BudgetBuddy.Endpoints.Roles;

internal sealed class CreateRoleEndpoint : IEndpoint
{
    public sealed record Request(
        string Name,
        string Description);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/v1/roles", async (
        Request request,
        ICommandHandler<CreateRoleCommand, Guid> handler,
        CancellationToken cancellationToken) =>
        {
            var command = new CreateRoleCommand(
                request.Name,
                request.Description);

            Result<Guid> result = await handler.Handle(
                command,
                cancellationToken).ConfigureAwait(false);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.RolesCreate)
        .WithTags(Tags.Roles)
        .Produces<Guid>()
        .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
