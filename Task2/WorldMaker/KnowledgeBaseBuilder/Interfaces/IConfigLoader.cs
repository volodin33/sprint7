using KnowledgeBaseBuilder.Models;

namespace KnowledgeBaseBuilder.Interfaces;

public interface IConfigLoader
{
    Task<WorldConfig> LoadAsync();
}
