using Microsoft.Extensions.Options;

namespace IntegrationTests.Authentication;

/// <summary>Stage 2: bad JWT settings stop the app at startup rather than at the first login.</summary>
public sealed class JwtConfigurationTests
{
    [Theory]
    [InlineData("Jwt:Secret", "", "Jwt:Secret")]
    [InlineData("Jwt:Secret", "31-bytes-is-one-byte-too-short!", "Jwt:Secret")]
    [InlineData("Jwt:Issuer", "", "Jwt:Issuer")]
    [InlineData("Jwt:Audience", " ", "Jwt:Audience")]
    [InlineData("Jwt:ExpirationInMinutes", "0", "Jwt:ExpirationInMinutes")]
    public void Startup_fails_on_invalid_jwt_settings(string key, string value, string expectedInMessage)
    {
        using var factory = BudgetBuddyFactory.WithSettings(new Dictionary<string, string> { [key] = value });

        Exception thrown = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        OptionsValidationException validation = FindInChain<OptionsValidationException>(thrown)
            ?? throw new Xunit.Sdk.XunitException($"Expected an OptionsValidationException, got: {thrown}");
        Assert.Contains(validation.Failures, f => f.Contains(expectedInMessage));
    }

    [Fact]
    public void A_32_byte_secret_is_accepted()
    {
        using var factory = BudgetBuddyFactory.WithSettings(new Dictionary<string, string>
        {
            ["Jwt:Secret"] = new string('x', 32)
        });

        HttpClient client = factory.CreateClient();

        Assert.NotNull(client);
    }

    private static T? FindInChain<T>(Exception? exception) where T : Exception
    {
        for (; exception is not null; exception = exception.InnerException)
        {
            if (exception is T match)
            {
                return match;
            }
            if (exception is AggregateException aggregate)
            {
                foreach (Exception inner in aggregate.InnerExceptions)
                {
                    if (FindInChain<T>(inner) is { } nested)
                    {
                        return nested;
                    }
                }
            }
        }
        return null;
    }
}
