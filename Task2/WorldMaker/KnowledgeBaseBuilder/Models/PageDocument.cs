namespace KnowledgeBaseBuilder.Models;

public class PageDocument
{
    public string Name { get; set; } = string.Empty;
    public string RawHtml { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public string CleanText { get; set; } = string.Empty;
    public string AnonymizedText { get; set; } = string.Empty;
}
