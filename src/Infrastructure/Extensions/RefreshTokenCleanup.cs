using Infrastructure.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel;

namespace Infrastructure.Extensions;

public static class RefreshTokenCleanup
{
    /// <summary>
    /// Deletes refresh tokens past their expiry. An expired token can never be redeemed, so
    /// keeping it adds nothing; revoked-but-unexpired tokens are kept because they are what
    /// lets a replayed token be recognised and its family revoked.
    /// </summary>
    public static async Task PurgeExpiredRefreshTokensAsync(this IApplicationBuilder app)
    {
        using IServiceScope scope = app.ApplicationServices.CreateScope();
        BBDbContext context = scope.ServiceProvider.GetRequiredService<BBDbContext>();
        DateTime now = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>().UtcNow;

        await context.RefreshTokens
            .Where(r => r.ExpiresOnUtc < now)
            .ExecuteDeleteAsync();
    }
}
