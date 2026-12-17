using Domain.Models;
using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Transactions;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using SharedKernel;
using Microsoft.AspNetCore.Mvc;

namespace BudgetBuddy.Endpoints.Transactions;

internal sealed class CreateTransactionEndpoint : IEndpoint
{
    public sealed record RequestDetail(
        TransactionType TransactionType,
        Guid AccountId,
        string Description,
        decimal Amount,
        DateOnly Date,
        Guid? CategoryId);
    public sealed record CreateTransactionRequest(List<RequestDetail> Requests);

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/v1/transactions", async (
        [FromBody]
        CreateTransactionRequest request,
        ICommandHandler<CreateTransactionCommand, List<int>> handler,
        CancellationToken cancellationToken) =>
        {
            var command = new CreateTransactionCommand(
                request.Requests.Select(r => new CreateTransactionDetail(
                    r.TransactionType,
                    r.AccountId,
                    r.Description,
                    r.Amount,
                    r.Date,
                    r.CategoryId
                )).ToList()
            );

            Result<List<int>> result = await handler.Handle(
                command,
                cancellationToken).ConfigureAwait(false);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.TransactionsWrite)
        .WithTags(Tags.Transactions)
        .Produces<List<int>>()
        .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
