using System.Text.Json;
using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace KnowledgeBaseBuilder.Services;

public class WikiCollector : ICollector
{
    private static readonly TimeSpan RequestDelay = TimeSpan.FromSeconds(1);

    private readonly HttpClient _httpClient;
    private readonly ILogger<WikiCollector> _logger;
    private readonly ResiliencePipeline<HttpResponseMessage> _retryPipeline;

    public WikiCollector(HttpClient httpClient, ILogger<WikiCollector> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _retryPipeline = new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Constant,
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .HandleResult(r => !r.IsSuccessStatusCode)
            })
            .Build();
    }

    public async Task<List<PageDocument>> CollectAsync(WorldConfig config)
    {
        _logger.LogInformation("Collecting {Count} pages...", config.Pages.Count);
        var documents = new List<PageDocument>();

        foreach (var pageName in config.Pages)
        {
            try
            {
                var document = await FetchPageAsync(pageName, config);
                if (document is not null)
                    documents.Add(document);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to collect page '{Page}', skipping.", pageName);
            }

            await Task.Delay(RequestDelay);
        }

        _logger.LogInformation("Collection complete. {Count}/{Total} pages fetched.", documents.Count,
            config.Pages.Count);
        return documents;
    }

    private async Task<PageDocument?> FetchPageAsync(string pageName, WorldConfig config)
    {
        var url = config.GetPageUrl(pageName);
        _logger.LogInformation("Fetching page: {Page}", pageName);

        var response = await _retryPipeline.ExecuteAsync(async ct => await _httpClient.GetAsync(url, ct));

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);

        if (!doc.RootElement.TryGetProperty("parse", out var parse))
        {
            _logger.LogWarning("Page '{Page}': no 'parse' field in response.", pageName);
            return null;
        }

        var rawHtml = parse
            .GetProperty("text")
            .GetProperty("*")
            .GetString() ?? string.Empty;

        return new PageDocument { Name = pageName, RawHtml = rawHtml };
    }
}
