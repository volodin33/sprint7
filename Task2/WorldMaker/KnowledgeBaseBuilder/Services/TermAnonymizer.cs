using System.Text.RegularExpressions;
using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using Microsoft.Extensions.Logging;

namespace KnowledgeBaseBuilder.Services;

public class TermAnonymizer(ILogger<TermAnonymizer> logger) : IAnonymizer
{
    public Task<List<PageDocument>> AnonymizeAsync(List<PageDocument> documents, WorldConfig config)
    {
        logger.LogInformation("Anonymizing {Count} documents...", documents.Count);

        var replacements = BuildReplacements(config.Dictionary);

        foreach (var doc in documents)
            doc.AnonymizedText = Apply(doc.CleanText, replacements);

        return Task.FromResult(documents);
    }

    private static List<(Regex Pattern, string Replacement)> BuildReplacements(
        Dictionary<string, string> dictionary)
    {
        return dictionary
            .OrderByDescending(kv => kv.Key.Split(' ').Length)
            .ThenByDescending(kv => kv.Key.Length)
            .Select(kv => (
                Pattern: new Regex($@"\b{Regex.Escape(kv.Key)}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled),
                Replacement: kv.Value
            ))
            .ToList();
    }

    private static string Apply(string text, List<(Regex Pattern, string Replacement)> replacements)
    {
        foreach (var (pattern, replacement) in replacements)
            text = pattern.Replace(text, replacement);
        return text;
    }
}
