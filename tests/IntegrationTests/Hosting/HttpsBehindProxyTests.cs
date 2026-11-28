using System.Net;
using Microsoft.AspNetCore.Http;

namespace IntegrationTests.Hosting;

/// <summary>
/// TLS is terminated by a reverse proxy; the app serves plain HTTP behind it. The app must
/// trust X-Forwarded-Proto only from configured proxies, redirect plain HTTP to HTTPS when
/// told the public port (before authentication), send HSTS on HTTPS, and never redirect
/// health probes.
/// </summary>
public sealed class HttpsBehindProxyTests
{
    private const string PublicHost = "budget.lan"; // not localhost: HSTS skips localhost by design
    private static readonly IPAddress Proxy = IPAddress.Parse("192.168.1.10");
    private static readonly IPAddress Stranger = IPAddress.Parse("203.0.113.7");

    [Fact]
    public async Task Plain_http_through_the_proxy_is_redirected_before_authentication()
    {
        using BudgetBuddyFactory factory = Behind(httpsPort: "443");

        HttpContext response = await SendAsync(factory, Proxy, "/users/me", forwardedProto: "http");

        Assert.Equal(StatusCodes.Status307TemporaryRedirect, response.Response.StatusCode); // not 401
        Assert.Equal($"https://{PublicHost}/users/me", response.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Redirect_uses_a_non_default_https_port()
    {
        using BudgetBuddyFactory factory = Behind(httpsPort: "8443");

        HttpContext response = await SendAsync(factory, Proxy, "/v1/accounts", forwardedProto: "http");

        Assert.Equal($"https://{PublicHost}:8443/v1/accounts", response.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task Https_through_the_proxy_is_served_with_hsts()
    {
        using BudgetBuddyFactory factory = Behind(httpsPort: "443");

        HttpContext health = await SendAsync(factory, Proxy, "/health", forwardedProto: "https");
        HttpContext protectedEndpoint = await SendAsync(factory, Proxy, "/users/me", forwardedProto: "https");

        Assert.Equal(StatusCodes.Status200OK, health.Response.StatusCode);
        Assert.True(health.Response.Headers.ContainsKey("Strict-Transport-Security"));
        Assert.Equal(StatusCodes.Status401Unauthorized, protectedEndpoint.Response.StatusCode); // reached auth
    }

    [Fact]
    public async Task Forwarded_proto_from_an_untrusted_address_is_ignored()
    {
        using BudgetBuddyFactory factory = Behind(httpsPort: "443");

        HttpContext response = await SendAsync(factory, Stranger, "/users/me", forwardedProto: "https");

        Assert.Equal(StatusCodes.Status307TemporaryRedirect, response.Response.StatusCode);
        Assert.False(response.Response.Headers.ContainsKey("Strict-Transport-Security"));
    }

    [Fact]
    public async Task Health_probes_over_plain_http_are_never_redirected()
    {
        using BudgetBuddyFactory factory = Behind(httpsPort: "443");

        HttpContext response = await SendAsync(factory, IPAddress.Parse("172.18.0.1"), "/health", forwardedProto: null);

        Assert.Equal(StatusCodes.Status200OK, response.Response.StatusCode);
        Assert.False(response.Response.Headers.ContainsKey("Strict-Transport-Security"));
    }

    [Fact]
    public async Task Without_an_https_port_the_app_leaves_redirection_to_the_proxy()
    {
        using BudgetBuddyFactory factory = Behind(httpsPort: null);

        HttpContext response = await SendAsync(factory, Proxy, "/users/me", forwardedProto: "http");

        Assert.Equal(StatusCodes.Status401Unauthorized, response.Response.StatusCode);
    }

    [Fact]
    public async Task Empty_values_from_compose_mean_not_configured()
    {
        using BudgetBuddyFactory factory = BudgetBuddyFactory.WithSettings(new Dictionary<string, string>
        {
            ["ReverseProxy:KnownNetworks:0"] = "",
            ["ReverseProxy:KnownProxies:0"] = " ",
            ["ReverseProxy:HttpsPort"] = "",
        });

        HttpContext response = await SendAsync(factory, Proxy, "/health", forwardedProto: "http");

        Assert.Equal(StatusCodes.Status200OK, response.Response.StatusCode);
    }

    [Theory]
    [InlineData("ReverseProxy:KnownNetworks:0", "192.168.1.0/99", "KnownNetworks")]
    [InlineData("ReverseProxy:KnownProxies:0", "not-an-ip", "KnownProxies")]
    public void Invalid_proxy_settings_stop_startup(string key, string value, string expectedInMessage)
    {
        using BudgetBuddyFactory factory = BudgetBuddyFactory.WithSettings(new Dictionary<string, string>
        {
            [key] = value
        });

        Exception thrown = Assert.ThrowsAny<Exception>(() => factory.Server);

        Assert.Contains(expectedInMessage, Flatten(thrown));
    }

    private static BudgetBuddyFactory Behind(string? httpsPort)
    {
        var settings = new Dictionary<string, string> { ["ReverseProxy:KnownNetworks:0"] = "192.168.1.0/24" };
        if (httpsPort is not null)
        {
            settings["ReverseProxy:HttpsPort"] = httpsPort;
        }
        return BudgetBuddyFactory.WithSettings(settings);
    }

    /// <summary>Sends a plain-HTTP request as if it arrived from <paramref name="from"/>.</summary>
    private static Task<HttpContext> SendAsync(
        BudgetBuddyFactory factory, IPAddress from, string path, string? forwardedProto) =>
        factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = from;
            context.Request.Method = HttpMethods.Get;
            context.Request.Scheme = "http";
            context.Request.Host = new HostString(PublicHost);
            context.Request.Path = path;
            if (forwardedProto is not null)
            {
                context.Request.Headers["X-Forwarded-Proto"] = forwardedProto;
                context.Request.Headers["X-Forwarded-For"] = "10.0.0.42";
            }
        });

    private static string Flatten(Exception exception) =>
        exception is AggregateException aggregate
            ? string.Join(" | ", aggregate.InnerExceptions.Select(Flatten))
            : exception.Message + (exception.InnerException is { } inner ? " | " + Flatten(inner) : "");
}
