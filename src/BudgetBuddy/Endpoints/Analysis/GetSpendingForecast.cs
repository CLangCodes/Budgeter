using Application.Abstractions.Authorization;
using Application.Abstractions.Messaging;
using Application.Analysis;
using BudgetBuddy.Extensions;
using BudgetBuddy.Http;
using SharedKernel;

namespace BudgetBuddy.Endpoints.Analysis;

internal sealed class GetSpendingForecastEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/analysis/{accountId:Guid}/spending-forecast", async (
        Guid accountId,
        DateOnly? startDate,
        DateOnly? endDate,
        IDateTimeProvider dateTimeProvider,
        IQueryHandler<GetSpendingForecastQuery, GetSpendingForecastResult> handler,
        CancellationToken cancellationToken) =>
        {
            // A forecast looks forward: by default, the next 30 days from today.
            var start = startDate ?? dateTimeProvider.UtcNowDateOnly;
            var end = endDate ?? start.AddDays(30);

            Result<GetSpendingForecastResult> result = await handler.Handle(
                new GetSpendingForecastQuery(accountId, start, end), cancellationToken).ConfigureAwait(false);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .HasPermission(Permissions.AnalysisRead)
        .WithTags(Tags.Analysis)
        .Produces<GetSpendingForecastResult>()
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
