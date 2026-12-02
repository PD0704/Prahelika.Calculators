using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Prahelika.Calculators.Api;

/// <summary>Production safeguards: a health check, the real client address behind a proxy, rate limiting and request logging.</summary>
public static class ApiHardening
{
    public static IServiceCollection AddApiHardening(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks();

        // Behind Render's proxy every request seems to come from the proxy. Read the real client address
        // from X-Forwarded-For, so each client gets its own limit. Only the last entry is used (the one the proxy added).
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();   // Render's proxy addresses are not fixed, and the app is only reachable through it
            options.KnownProxies.Clear();
        });

        // Only the method, path, status and duration: never the query string, which holds people's numbers and dates.
        services.AddHttpLogging(options =>
        {
            options.LoggingFields = HttpLoggingFields.RequestMethod
                                    | HttpLoggingFields.RequestPath
                                    | HttpLoggingFields.ResponseStatusCode
                                    | HttpLoggingFields.Duration;
            options.CombineLogs = true;   // one line per request
        });

        services.Configure<RateLimitSettings>(configuration.GetSection(RateLimitSettings.SectionName));
        services.AddRateLimiter(_ => { });

        // Read the settings when the limiter is first needed, so tests can change them.
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitSettings>>((options, settings) =>
        {
            int permitLimit = Math.Max(1, settings.Value.PermitLimit);
            var window = TimeSpan.FromSeconds(Math.Max(1, settings.Value.WindowSeconds));

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;   // the default is 503

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                // Only the calculator endpoints are limited. The health check, Swagger and the API description are not.
                if (!context.Request.Path.StartsWithSegments("/api"))
                {
                    return RateLimitPartition.GetNoLimiter("not-the-api");
                }

                string client = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = window,
                    QueueLimit = 0   // over the limit: refuse at once, do not queue
                });
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                var http = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    http.Response.Headers[HeaderNames.RetryAfter] =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RateLimiting")
                    .LogWarning("Rate limit reached for {Path}", http.Request.Path.Value);

                // The same problem-details format as every other error from this API.
                await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many requests",
                        Detail = $"Limit of {permitLimit} requests per {window.TotalSeconds:0} seconds reached. Try again later.",
                        Extensions = { ["code"] = "RateLimited" }
                    }
                });
            };
        });

        return services;
    }

    public static WebApplication UseApiHardening(this WebApplication app)
    {
        app.UseForwardedHeaders();   // first, so everything after it sees the real client address

        // Render calls /health every few seconds. Keep it out of the log.
        app.UseWhen(context => !context.Request.Path.StartsWithSegments("/health"),
                    branch => branch.UseHttpLogging());

        app.UseRateLimiter();
        return app;
    }
}