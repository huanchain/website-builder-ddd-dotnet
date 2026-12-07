using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.QueryDsl;
using Elastic.Transport;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WebsiteBuilder.Application.Common.Interfaces;
using WebsiteBuilder.Application.DTOs;
using WebsiteBuilder.Domain.Aggregates.Websites;
using WebsiteBuilder.Domain.Aggregates.Websites.Enums;

namespace WebsiteBuilder.Infrastructure.Search;

public sealed class ElasticsearchWebsiteSearchService : IWebsiteSearchService
{
    private readonly ElasticsearchOptions _options;
    private readonly ILogger<ElasticsearchWebsiteSearchService> _logger;
    private readonly ElasticsearchClient? _client;
    private volatile bool _indexEnsured;

    public ElasticsearchWebsiteSearchService(
        IOptions<ElasticsearchOptions> options,
        ILogger<ElasticsearchWebsiteSearchService> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.Uri))
        {
            _logger.LogInformation("Elasticsearch search service disabled via configuration.");
            return;
        }

        var settings = new ElasticsearchClientSettings(new Uri(_options.Uri))
            .DefaultIndex(_options.IndexName)
            .RequestTimeout(TimeSpan.FromSeconds(5));

        if (!string.IsNullOrWhiteSpace(_options.Username) && !string.IsNullOrWhiteSpace(_options.Password))
        {
            settings.Authentication(new BasicAuthentication(_options.Username, _options.Password));
        }

        _client = new ElasticsearchClient(settings);
    }

    public async Task IndexWebsiteAsync(Website website, CancellationToken cancellationToken = default)
    {
        if (_client is null) return;

        try
        {
            await EnsureIndexAsync(cancellationToken);
            var doc = WebsiteDocumentMapper.ToDocument(website);
            var response = await _client.IndexAsync(doc, idx => idx
                .Index(_options.IndexName)
                .Id(doc.Id.ToString()),
                cancellationToken);

            if (!response.IsValidResponse)
            {
                _logger.LogWarning("Elasticsearch index failed for website {WebsiteId}: {Reason}",
                    website.Id, response.DebugInformation);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Elasticsearch index error for website {WebsiteId}.", website.Id);
        }
    }

    public async Task DeleteWebsiteAsync(Guid websiteId, CancellationToken cancellationToken = default)
    {
        if (_client is null) return;

        try
        {
            await _client.DeleteAsync<WebsiteSearchDocument>(
                websiteId.ToString(),
                d => d.Index(_options.IndexName),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Elasticsearch delete error for website {WebsiteId}.", websiteId);
        }
    }

    public async Task<WebsiteSearchResponseDto> SearchWebsitesAsync(
        string query,
        Guid? ownerId = null,
        bool publishedOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var trimmed = query.Trim();

        if (_client is null)
        {
            return new WebsiteSearchResponseDto(trimmed, 0, page, pageSize, "disabled", []);
        }

        try
        {
            await EnsureIndexAsync(cancellationToken);

            var filters = new List<Query>();
            if (ownerId.HasValue)
            {
                filters.Add(new TermQuery(new Field("ownerId")) { Value = ownerId.Value.ToString() });
            }

            if (publishedOnly)
            {
                filters.Add(new TermQuery(new Field("status")) { Value = WebsiteStatus.Published.ToString() });
            }

            Query textQuery = string.IsNullOrWhiteSpace(trimmed)
                ? new MatchAllQuery()
                : new MultiMatchQuery
                {
                    Query = trimmed,
                    Fields = Fields.FromStrings(["name^3", "subdomain^2.5", "pageTitles^2", "description^1.5", "searchableContent"]),
                    Fuzziness = new Fuzziness("AUTO"),
                    Type = TextQueryType.BestFields
                };

            var response = await _client.SearchAsync<WebsiteSearchDocument>(s => s
                .Index(_options.IndexName)
                .From((page - 1) * pageSize)
                .Size(pageSize)
                .Query(q => q.Bool(b => b
                    .Must([textQuery])
                    .Filter(filters))),
                cancellationToken);

            if (!response.IsValidResponse)
            {
                _logger.LogWarning("Elasticsearch search failed: {Debug}", response.DebugInformation);
                return new WebsiteSearchResponseDto(trimmed, 0, page, pageSize, "elasticsearch-error", []);
            }

            var hits = response.Hits
                .Where(h => h.Source is not null)
                .Select(h => new WebsiteSearchHitDto(
                    h.Source!.Id,
                    h.Source.Name,
                    h.Source.Subdomain,
                    h.Source.Description,
                    h.Source.Status,
                    h.Source.PageTitles,
                    h.Source.PublishedVersion,
                    h.Score ?? 0,
                    h.Source.UpdatedAtUtc))
                .ToList();

            return new WebsiteSearchResponseDto(
                trimmed,
                response.Total,
                page,
                pageSize,
                "elasticsearch",
                hits);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Elasticsearch search unavailable for query '{Query}'.", trimmed);
            return new WebsiteSearchResponseDto(trimmed, 0, page, pageSize, "elasticsearch-unavailable", []);
        }
    }

    public async Task<int> ReindexAllAsync(IReadOnlyList<Website> websites, CancellationToken cancellationToken = default)
    {
        if (_client is null || websites.Count == 0) return 0;

        try
        {
            await EnsureIndexAsync(cancellationToken);
            var docs = websites.Select(WebsiteDocumentMapper.ToDocument).ToList();

            var response = await _client.BulkAsync(b => b
                .Index(_options.IndexName)
                .IndexMany(docs, (desc, doc) => desc.Id(doc.Id.ToString())),
                cancellationToken);

            if (!response.IsValidResponse)
            {
                _logger.LogWarning("Elasticsearch bulk reindex reported errors: {Debug}", response.DebugInformation);
                return 0;
            }

            return docs.Count;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Elasticsearch bulk reindex failed.");
            return 0;
        }
    }

    private async Task EnsureIndexAsync(CancellationToken cancellationToken)
    {
        if (_indexEnsured || _client is null) return;

        var exists = await _client.Indices.ExistsAsync(_options.IndexName, cancellationToken);
        if (!exists.Exists)
        {
            var create = await _client.Indices.CreateAsync<WebsiteSearchDocument>(_options.IndexName, c => c
                .Mappings(m => m
                    .Properties(p => p
                        .Keyword(k => k.Id)
                        .Keyword(k => k.OwnerId)
                        .Text(t => t.Name)
                        .Keyword(k => k.Subdomain)
                        .Text(t => t.Description)
                        .Keyword(k => k.Status)
                        .Text(t => t.PageTitles)
                        .Text(t => t.SearchableContent)
                        .IntegerNumber(n => n.PublishedVersion)
                        .Date(d => d.UpdatedAtUtc))),
                cancellationToken);

            if (create.IsValidResponse)
            {
                _logger.LogInformation("Created Elasticsearch index '{IndexName}'.", _options.IndexName);
            }
        }

        _indexEnsured = true;
    }
}
