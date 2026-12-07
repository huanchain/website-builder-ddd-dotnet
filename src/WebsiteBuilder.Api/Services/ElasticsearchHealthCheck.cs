using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using WebsiteBuilder.Infrastructure.Search;

namespace WebsiteBuilder.Api.Services;

public sealed class ElasticsearchHealthCheck(IOptions<ElasticsearchOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        if (!opts.Enabled)
        {
            return HealthCheckResult.Healthy("Elasticsearch disabled by config.");
        }

        try
        {
            var settings = new ElasticsearchClientSettings(new Uri(opts.Uri))
                .RequestTimeout(TimeSpan.FromSeconds(3));

            if (!string.IsNullOrWhiteSpace(opts.Username) && !string.IsNullOrWhiteSpace(opts.Password))
            {
                settings.Authentication(new BasicAuthentication(opts.Username, opts.Password));
            }

            var client = new ElasticsearchClient(settings);
            var ping = await client.PingAsync(cancellationToken);

            return ping.IsValidResponse
                ? HealthCheckResult.Healthy($"Elasticsearch reachable at {opts.Uri}.")
                : HealthCheckResult.Unhealthy($"Elasticsearch ping failed: {ping.DebugInformation}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Elasticsearch unreachable.", ex);
        }
    }
}
