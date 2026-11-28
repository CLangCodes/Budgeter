using Application.Abstractions.Messaging;
using Application.Users;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;

namespace BudgetBuddy.Endpoints.Users;

/// <summary>
/// Logging out needs no permission beyond being signed in (the fallback policy),
/// and only ever touches the caller's own sessions.
/// </summary>
internal sealed class Logout : IEndpoint
{
    public sealed record Request(string RefreshToken);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/v1/users/logout", async (
            [FromBody]
            Request request,
            ICommandHandler<LogoutCommand> handler,
            CancellationToken cancellationToken) =>
        {
            Result result = await handler.Handle(
                new LogoutCommand(request.RefreshToken),
                cancellationToken).ConfigureAwait(false);
            return result.Match(Results.NoContent, CustomResults.Problem);
        })
        .WithTags(Tags.Users)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        app.MapPost("/v1/users/logout-all", async (
            ICommandHandler<LogoutAllCommand> handler,
            CancellationToken cancellationToken) =>
        {
            Result result = await handler.Handle(
                new LogoutAllCommand(),
                cancellationToken).ConfigureAwait(false);
            return result.Match(Results.NoContent, CustomResults.Problem);
        })
        .WithTags(Tags.Users)
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
