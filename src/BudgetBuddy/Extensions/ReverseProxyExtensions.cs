using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace BudgetBuddy.Extensions;

/// <summary>
/// HTTPS when TLS is terminated by a reverse proxy in front of the app (staging, production).
/// <para>
/// The app itself serves plain HTTP (port 8080 in the container). The proxy tells it the
/// original scheme and client address through <c>X-Forwarded-Proto</c> / <c>X-Forwarded-For</c>.
/// Those headers are trusted only from the proxies or networks listed here, because anyone
/// who can reach the app directly could otherwise claim to be on HTTPS or spoof their IP.
/// </para>
/// <para>
/// Configuration (section <c>ReverseProxy</c>, e.g. env vars <c>ReverseProxy__KnownNetworks__0</c>):
/// <list type="bullet">
/// <item><c>KnownProxies</c>: proxy IP addresses, e.g. <c>192.168.1.10</c>.</item>
/// <item><c>KnownNetworks</c>: CIDR ranges, e.g. <c>172.16.0.0/12</c> for Docker bridge networks.</item>
/// <item><c>HttpsPort</c>: the public HTTPS port (usually 443). When set, plain-HTTP requests are
/// redirected to it. When unset (outside Development), the app does not redirect and the proxy
/// is expected to.</item>
/// </list>
/// Loopback is always trusted (the ASP.NET Core default).
/// </para>
/// </summary>
internal static class ReverseProxyExtensions
{
    public const string SectionName = "ReverseProxy";

    internal sealed class ReverseProxySettings
    {
        public string[] KnownProxies { get; init; } = [];
        public string[] KnownNetworks { get; init; } = [];
        public int? HttpsPort { get; init; }
    }

    internal static IServiceCollection AddReverseProxySupport(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ReverseProxySettings settings = Read(configuration);

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            // Not X-Forwarded-Host: the proxy should pass the original Host header through,
            // and trusting a forwarded host would let callers influence generated URLs.
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            foreach (string proxy in NonEmpty(settings.KnownProxies))
            {
                options.KnownProxies.Add(IPAddress.TryParse(proxy, out IPAddress? address)
                    ? address
                    : throw new InvalidOperationException(
                        $"{SectionName}:KnownProxies contains '{proxy}', which is not an IP address."));
            }

            foreach (string network in NonEmpty(settings.KnownNetworks))
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.TryParse(network, out System.Net.IPNetwork parsed)
                    ? parsed
                    : throw new InvalidOperationException(
                        $"{SectionName}:KnownNetworks contains '{network}', which is not a CIDR range such as 172.16.0.0/12."));
            }
        });

        if (settings.HttpsPort is { } port)
        {
            services.AddHttpsRedirection(options => options.HttpsPort = port);
        }

        return services;
    }

    /// <summary>Must run first, so every later middleware sees the original scheme and client IP.</summary>
    internal static WebApplication UseReverseProxyForwardedHeaders(this WebApplication app)
    {
        app.UseForwardedHeaders();
        return app;
    }

    /// <summary>HSTS and HTTP-to-HTTPS redirection. Must run before authentication.</summary>
    internal static WebApplication UseHttpsEnforcement(this WebApplication app)
    {
        ReverseProxySettings settings = Read(app.Configuration);

        if (!app.Environment.IsDevelopment())
        {
            // Only sent on HTTPS responses (after forwarded headers have restored the scheme).
            app.UseHsts();
        }

        // In Development the port comes from the launch profile's https URL.
        bool redirect = app.Environment.IsDevelopment() || settings.HttpsPort is not null;
        if (!redirect)
        {
            app.Logger.LogInformation(
                "HTTPS redirection is off: {Key} is not set, so the reverse proxy is expected to redirect HTTP to HTTPS.",
                $"{SectionName}:HttpsPort");
            return app;
        }

        if (!app.Environment.IsDevelopment()
            && !NonEmpty(settings.KnownProxies).Any()
            && !NonEmpty(settings.KnownNetworks).Any())
        {
            app.Logger.LogWarning(
                "{Key} is set but no {Proxies} or {Networks} are configured, so only a proxy on loopback is trusted. " +
                "If the TLS proxy reaches the app from another address (including a Docker bridge such as 172.17.0.1), " +
                "its X-Forwarded-Proto header is ignored and every request is redirected in a loop.",
                $"{SectionName}:HttpsPort", $"{SectionName}:KnownProxies", $"{SectionName}:KnownNetworks");
        }

        // Health probes from inside the network use plain HTTP and must not be redirected.
        app.UseWhen(
            context => !context.Request.Path.StartsWithSegments("/health"),
            branch => branch.UseHttpsRedirection());

        return app;
    }

    private static ReverseProxySettings Read(IConfiguration configuration) =>
        configuration.GetSection(SectionName).Get<ReverseProxySettings>() ?? new ReverseProxySettings();

    // Compose passes unset variables as empty strings; treat those as absent.
    private static IEnumerable<string> NonEmpty(IEnumerable<string> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim());
}
