using System.Text.Json;
using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KnowledgeBaseBuilder.Services;

public class ConfigLoader(IOptions<WorldConfigSettings> options, ILogger<ConfigLoader> logger)
    : IConfigLoader
{
    private const string DataPathEnvVar = "APP_DATA_PATH";
    private readonly WorldConfigSettings _settings = options.Value;

    public async Task<WorldConfig> LoadAsync()
    {
        var dataPath = Environment.GetEnvironmentVariable(DataPathEnvVar)
            ?? throw new InvalidOperationException($"Environment variable '{DataPathEnvVar}' is not set.");

        var filePath = Path.Combine(dataPath, _settings.FilePath);

        logger.LogInformation("Loading world config from: {FilePath}", filePath);

        await using var stream = File.OpenRead(filePath);
        var config = await JsonSerializer.DeserializeAsync<WorldConfig>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Failed to deserialize world.json");

        logger.LogInformation(
            "Config loaded: {PageCount} pages, {TermCount} dictionary terms.",
            config.Pages.Count,
            config.Dictionary.Count);

        return config;
    }
}
