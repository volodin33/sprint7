using System.Text.Json;
using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using Microsoft.Extensions.Logging;

namespace KnowledgeBaseBuilder.Services;

public class FileExporter(ILogger<FileExporter> logger) : IExporter
{
    private const string DataPathEnvVar  = "APP_DATA_PATH";
    private const string OutputDir       = "output";
    private const string KnowledgeBaseDir = "knowledge_base";
    private const string TermsMapFile   = "terms_map.json";

    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    public async Task ExportAsync(List<PageDocument> documents, WorldConfig config)
    {
        logger.LogInformation("Exporting {Count} documents...", documents.Count);

        var dataPath = Environment.GetEnvironmentVariable(DataPathEnvVar)
            ?? throw new InvalidOperationException($"Environment variable '{DataPathEnvVar}' is not set.");

        var kbPath = Path.Combine(dataPath, OutputDir, KnowledgeBaseDir);
        if(!Directory.Exists(kbPath))
        {
            Directory.CreateDirectory(kbPath);
        }

        foreach (var doc in documents)
        {
            var fileName = $"{ToSafeName(doc.Name)}.txt";
            var filePath = Path.Combine(kbPath, fileName);
            await File.WriteAllTextAsync(filePath, doc.AnonymizedText);
            logger.LogInformation("Saved: {File}", filePath);
        }

        var termsMapPath = Path.Combine(dataPath, OutputDir, TermsMapFile);
        var json = JsonSerializer.Serialize(config.Dictionary, PrettyJson);
        await File.WriteAllTextAsync(termsMapPath, json);
        logger.LogInformation("Terms map saved: {File}", termsMapPath);
    }

    private static string ToSafeName(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
