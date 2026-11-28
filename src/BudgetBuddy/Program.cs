using Application;
using BudgetBuddy;
using BudgetBuddy.Extensions;
using HealthChecks.UI.Client;
using Infrastructure;
using Infrastructure.Extensions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddInfrastructure(builder.Configuration)
    .AddApplication()
    .AddServer()
    .AddReverseProxySupport(builder.Configuration);

var app = builder.Build();

// Pipeline order matters:
//   1. forwarded headers: restore the original scheme/client IP from the TLS-terminating proxy
//   2. exception handler: turn any unhandled exception into a ProblemDetails 500
//   3. HSTS + HTTPS redirection: before auth, so plain HTTP is redirected rather than given a 401
//   4. authentication / authorization
app.UseReverseProxyForwardedHeaders();
app.UseExceptionHandler();
app.UseHttpsEnforcement();

app.MapEndpoints();
app.ApplyMigrations();
await app.SeedIdentityRolesAsync();
await app.BackfillOwnershipAsync();
await app.PurgeExpiredRefreshTokensAsync();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
}).AllowAnonymous();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference(options =>
    {
        options.WithTheme(ScalarTheme.Mars);
    }).AllowAnonymous();
}
app.UseAuthentication();
app.UseAuthorization();

app.Run();

// Exposes the entry point to WebApplicationFactory<Program> in integration tests.
public partial class Program;
