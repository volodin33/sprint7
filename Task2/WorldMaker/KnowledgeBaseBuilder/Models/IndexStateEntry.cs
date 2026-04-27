namespace KnowledgeBaseBuilder.Models;

public class IndexStateEntry
{
    // "indexed" — файл есть в knowledge_base и в FAISS
    // "removed" — страница убрана из world.json, .txt удалён
    public string Status { get; set; } = "indexed";
    public string? Hash { get; set; }
    public string UpdatedAt { get; set; } = DateTime.UtcNow.ToString("O");
}