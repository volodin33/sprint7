using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using Microsoft.Extensions.Logging;

namespace KnowledgeBaseBuilder.Pipeline;

public class KnowledgePipeline(
    IConfigLoader configLoader,
    ICollector    collector,
    ICleaner      cleaner,
    IAnonymizer   anonymizer,
    IExporter     exporter,
    ILogger<KnowledgePipeline> logger)
{
    private const string DataPathEnvVar = "APP_DATA_PATH";

    private static string DefaultIndexState =>
        Path.Combine(Environment.GetEnvironmentVariable(DataPathEnvVar) ?? ".", "index_state.json");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public async Task RunAsync(string[] args)
    {
        logger.LogInformation("Pipeline started.");

        var config         = await configLoader.LoadAsync();
        var indexStatePath = GetArg(args, "--index-state") ?? DefaultIndexState;
        var indexState     = await LoadIndexStateAsync(indexStatePath);
        var kbPath         = Path.Combine(Environment.GetEnvironmentVariable(DataPathEnvVar) ?? ".", "output", "knowledge_base");
        var now            = DateTime.UtcNow.ToString("O");

        var (toAdd, toCheck, toRemove) = ComputeDiff(config, indexState);

        ApplyRemoves(toRemove, kbPath, indexState, now);
        var (docsToProcess, addedCount, updatedCount, skipCount, collectErrors) =
            await CollectAndBuildDocsAsync(toAdd, toCheck, config, indexState);

        if (docsToProcess.Count > 0)
            await AnonymizeAndExportAsync(docsToProcess, config, indexState, now);

        await FinalizeAsync(indexStatePath, GetArg(args, "--index-path"), kbPath, indexState, docsToProcess);

        logger.LogInformation(
            "Pipeline completed: Add={Add}, Update={Update}, Skip={Skip}, Remove={Remove}, Errors={Errors}",
            addedCount, updatedCount, skipCount, toRemove.Count, collectErrors);

        PrintStats(addedCount, updatedCount, skipCount, toRemove.Count, collectErrors, docsToProcess.Count);
    }

    private static (List<string> ToAdd, List<string> ToCheck, List<string> ToRemove) ComputeDiff(
        WorldConfig config, Dictionary<string, IndexStateEntry> indexState)
    {
        var desiredPages = config.Pages.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAdd = config.Pages
            .Where(p => !indexState.TryGetValue(p, out var e) || e.Status == "removed")
            .ToList();

        var toCheck = config.Pages
            .Where(p => indexState.TryGetValue(p, out var e) && e.Status == "indexed")
            .ToList();

        var toRemove = indexState
            .Where(kv => kv.Value.Status == "indexed" && !desiredPages.Contains(kv.Key))
            .Select(kv => kv.Key)
            .ToList();

        return (toAdd, toCheck, toRemove);
    }

    private void ApplyRemoves(List<string> toRemove, string kbPath, Dictionary<string, IndexStateEntry> indexState, string now)
    {
        foreach (var name in toRemove)
        {
            var filePath = Path.Combine(kbPath, $"{ToSafeName(name)}.txt");
            if (File.Exists(filePath))
                File.Delete(filePath);
            
            indexState[name] = new IndexStateEntry { Status = "removed", Hash = null, UpdatedAt = now };
            logger.LogInformation("Remove: {Entity}", name);
        }
    }

    private async Task<(List<PageDocument> Docs, int Added, int Updated, int Skipped, int Errors)>
        CollectAndBuildDocsAsync(List<string> toAdd, List<string> toCheck,
                                 WorldConfig config, Dictionary<string, IndexStateEntry> indexState)
    {
        var docs   = new List<PageDocument>();
        var errors = 0;

        var addedDocs = await collector.CollectAsync(new WorldConfig { BaseUrl = config.BaseUrl, Pages = toAdd, Dictionary = config.Dictionary });
        errors += toAdd.Count - addedDocs.Count;
        await cleaner.CleanAsync(addedDocs);
        
        foreach (var doc in addedDocs)
        {
            doc.ContentHash = ComputeHash(doc.CleanText);
            docs.Add(doc);
        }

        var checkedDocs = await collector.CollectAsync(new WorldConfig { BaseUrl = config.BaseUrl, Pages = toCheck, Dictionary = config.Dictionary });
        errors += toCheck.Count - checkedDocs.Count;
        await cleaner.CleanAsync(checkedDocs);
        var skipCount = 0;
        foreach (var doc in checkedDocs)
        {
            doc.ContentHash = ComputeHash(doc.CleanText);
            if (indexState.TryGetValue(doc.Name, out var entry) && entry.Hash == doc.ContentHash)
            {
                skipCount++;
                logger.LogInformation("Skip (no change): {Entity}", doc.Name);
            }
            else
            {
                docs.Add(doc);
                logger.LogInformation("Update (content changed): {Entity}", doc.Name);
            }
        }

        return (docs, addedDocs.Count, docs.Count - addedDocs.Count, skipCount, errors);
    }

    private async Task AnonymizeAndExportAsync(
        List<PageDocument> docs, WorldConfig config,
        Dictionary<string, IndexStateEntry> indexState, string now)
    {
        docs = await anonymizer.AnonymizeAsync(docs, config);
        await exporter.ExportAsync(docs, config);

        foreach (var doc in docs)
        {
            indexState[doc.Name] = new IndexStateEntry
            {
                Status = "indexed",
                Hash = doc.ContentHash,
                UpdatedAt = now,
            };
        }
    }

    private static async Task FinalizeAsync(
        string indexStatePath, string? indexPath, string kbPath,
        Dictionary<string, IndexStateEntry> indexState, List<PageDocument> processed)
    {
        await SaveIndexStateAsync(indexStatePath, indexState);

        if (indexPath is not null)
        {
            await WriteNewFilesListAsync(processed, kbPath, indexPath);
        }
    }

    private static void PrintStats(
        int added, int updated, int skipped, int removed, int errors, int filesFound)
    {
        Console.WriteLine($"ADDED:{added}");
        Console.WriteLine($"UPDATED:{updated}");
        Console.WriteLine($"SKIPPED:{skipped}");
        Console.WriteLine($"REMOVED:{removed}");
        Console.WriteLine($"ERRORS:{errors}");
        Console.WriteLine($"FILES_FOUND:{filesFound}");
    }

    private static async Task WriteNewFilesListAsync(
        List<PageDocument> documents, string kbPath, string indexPath)
    {
        var exportedPaths = documents
            .Select(d => Path.Combine(kbPath, $"{ToSafeName(d.Name)}.txt"))
            .ToList();

        Directory.CreateDirectory(indexPath);
        await File.WriteAllTextAsync(
            Path.Combine(indexPath, "new_files.json"),
            JsonSerializer.Serialize(exportedPaths, JsonOpts));
    }

    private static string? GetArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name)
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static async Task<Dictionary<string, IndexStateEntry>> LoadIndexStateAsync(string path)
    {
        if (!File.Exists(path)) 
            return new Dictionary<string, IndexStateEntry>();
        try
        {
            var json = await File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<Dictionary<string, IndexStateEntry>>(json, JsonOpts)
                   ?? new Dictionary<string, IndexStateEntry>();
        }
        catch
        {
            return new Dictionary<string, IndexStateEntry>();
        }
    }

    private static Task SaveIndexStateAsync(string path, Dictionary<string, IndexStateEntry> state) =>
        File.WriteAllTextAsync(path, JsonSerializer.Serialize(state, JsonOpts));
    
    private static string ComputeHash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    
    private static string ToSafeName(string name) =>
        string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
