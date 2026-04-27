using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using Microsoft.Extensions.Logging;

namespace KnowledgeBaseBuilder.Services;

public partial class HtmlCleaner(ILogger<HtmlCleaner> logger) : ICleaner
{
    private static readonly string[] RemovedTags = ["table", "nav", "aside", "sup", "script", "style"];
    private static readonly string[] RemovedClasses = ["toc", "navbox", "infobox", "references", "reflist"];

    public Task<List<PageDocument>> CleanAsync(List<PageDocument> documents)
    {
        logger.LogInformation("Cleaning HTML for {Count} documents...", documents.Count);

        foreach (var doc in documents)
            doc.CleanText = Clean(doc.RawHtml);

        return Task.FromResult(documents);
    }

    private string Clean(string rawHtml)
    {
        var htmlDoc = new HtmlDocument();
        htmlDoc.LoadHtml(rawHtml);

        RemoveNodesByTag(htmlDoc);
        RemoveNodesByClass(htmlDoc);

        var text = ExtractText(htmlDoc);
        return NormalizeWhitespace(text);
    }

    private static void RemoveNodesByTag(HtmlDocument doc)
    {
        foreach (var tag in RemovedTags)
        {
            var nodes = doc.DocumentNode.SelectNodes($"//{tag}");
            if (nodes is null) continue;
            foreach (var node in nodes.ToList())
                node.Remove();
        }
    }

    private static void RemoveNodesByClass(HtmlDocument doc)
    {
        foreach (var cls in RemovedClasses)
        {
            var nodes = doc.DocumentNode.SelectNodes(
                $"//*[contains(concat(' ', normalize-space(@class), ' '), ' {cls} ')]");
            if (nodes is null) continue;
            foreach (var node in nodes.ToList())
                node.Remove();
        }
    }

    private static string ExtractText(HtmlDocument doc)
    {
        // Берём только теги <p> — основной текст статьи без заголовков и списков
        var paragraphs = doc.DocumentNode.SelectNodes("//p");
        if (paragraphs is null)
            return doc.DocumentNode.InnerText;

        var sb = new StringBuilder();
        foreach (var p in paragraphs)
        {
            var text = HtmlEntity.DeEntitize(p.InnerText).Trim();
            if (!string.IsNullOrEmpty(text))
                sb.AppendLine(text);
        }
        return sb.ToString();
    }

    private static string NormalizeWhitespace(string text)
    {
        text = MultipleSpaces().Replace(text, " ");
        text = MultipleNewlines().Replace(text, "\n\n");
        return text.Trim();
    }

    [GeneratedRegex(@"[^\S\n]+")]
    private static partial Regex MultipleSpaces();

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex MultipleNewlines();
}
