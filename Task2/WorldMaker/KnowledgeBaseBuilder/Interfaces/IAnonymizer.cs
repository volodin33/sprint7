using KnowledgeBaseBuilder.Models;

namespace KnowledgeBaseBuilder.Interfaces;

public interface IAnonymizer
{
    Task<List<PageDocument>> AnonymizeAsync(List<PageDocument> documents, WorldConfig config);
}
