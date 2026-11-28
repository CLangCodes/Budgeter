using SharedKernel;

namespace Application.Analysis;

public static class AnalysisErrors
{
    public const int MaxForecastYears = 5;

    public static readonly Error EndBeforeStart = Error.Problem(
        "Analysis.EndBeforeStart",
        "EndDate cannot be before StartDate.");

    public static readonly Error ForecastInPast = Error.Problem(
        "Analysis.ForecastInPast",
        "A forecast must end today or later. Use categorical spending or transactions for past periods.");

    public static readonly Error ForecastTooLong = Error.Problem(
        "Analysis.ForecastTooLong",
        $"A forecast can cover at most {MaxForecastYears} years.");
}
