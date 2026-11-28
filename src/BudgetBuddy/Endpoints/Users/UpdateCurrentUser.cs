using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Users;
using SharedKernel;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using Microsoft.AspNetCore.Mvc;

namespace BudgetBuddy.Endpoints.Users;

internal sealed class UpdateCurrentUser : IEndpoint
{
    internal sealed record Request(string PhoneNumber, bool EnableNotification);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/v1/users/me", async (
            [FromBody]
            Request request,
            ICommandHandler<UpdateCurrentUserCommand, UserResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<UserResponse> result = await handler.Handle(
                new UpdateCurrentUserCommand(
                    request.PhoneNumber,
                    request.EnableNotification
                ), cancellationToken);

            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.UsersUpdate)
        .Produces<UserResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithTags(Tags.Users);
    }
}
