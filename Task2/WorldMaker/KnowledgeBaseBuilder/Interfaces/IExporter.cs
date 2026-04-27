using KnowledgeBaseBuilder.Models;

namespace KnowledgeBaseBuilder.Interfaces;

public interface IExporter
{
    Task ExportAsync(List<PageDocument> documents, WorldConfig config);
}
