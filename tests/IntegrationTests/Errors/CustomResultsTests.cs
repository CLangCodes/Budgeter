using BudgetBuddy.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedKernel;

namespace IntegrationTests.Errors;

/// <summary>Stage 3: every error type maps to the right status, and server failures stay opaque.</summary>
public sealed class CustomResultsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Problem, 400)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.Failure, 500)]
    public void Error_type_maps_to_status_code(ErrorType type, int expectedStatus)
    {
        var problem = (ProblemHttpResult)CustomResults.Problem(
            Result.Failure(new Error("Test.Code", "Test description", type)));

        Assert.Equal(expectedStatus, problem.StatusCode);
    }

    [Fact]
    public void Server_failures_hide_their_code_and_description()
    {
        var problem = (ProblemHttpResult)CustomResults.Problem(
            Result.Failure(Error.Failure("Users.RoleAssignmentFailed", "internal detail")));

        Assert.Equal("Server failure", problem.ProblemDetails.Title);
        Assert.DoesNotContain("internal detail", problem.ProblemDetails.Detail);
    }

    [Fact]
    public void Client_errors_expose_their_code_and_description()
    {
        var problem = (ProblemHttpResult)CustomResults.Problem(
            Result.Failure(Error.Forbidden("Users.Unauthorized", "Not allowed")));

        Assert.Equal("Users.Unauthorized", problem.ProblemDetails.Title);
        Assert.Equal("Not allowed", problem.ProblemDetails.Detail);
    }
}
