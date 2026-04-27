namespace KnowledgeBaseBuilder.Models;

public class WorldConfig
{
    public string BaseUrl { get; init; } = string.Empty;
    public List<string> Pages { get; init; } = [];
    public Dictionary<string, string> Dictionary { get; init; } = new();
    public string GetPageUrl(string pageName) => BaseUrl.Replace("{pageName}", Uri.EscapeDataString(pageName));
}
