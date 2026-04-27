using KnowledgeBaseBuilder.Models;

namespace KnowledgeBaseBuilder.Interfaces;

public interface ICollector
{
    Task<List<PageDocument>> CollectAsync(WorldConfig config);
}
