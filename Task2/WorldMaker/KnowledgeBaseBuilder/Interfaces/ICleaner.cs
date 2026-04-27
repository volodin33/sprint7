using KnowledgeBaseBuilder.Models;

namespace KnowledgeBaseBuilder.Interfaces;

public interface ICleaner
{
    Task<List<PageDocument>> CleanAsync(List<PageDocument> documents);
}
