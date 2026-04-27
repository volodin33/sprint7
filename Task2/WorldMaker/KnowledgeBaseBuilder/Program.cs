using KnowledgeBaseBuilder.Interfaces;
using KnowledgeBaseBuilder.Models;
using KnowledgeBaseBuilder.Pipeline;
using KnowledgeBaseBuilder.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var services = new ServiceCollection();

services.AddOptions<WorldConfigSettings>().Bind(configuration.GetSection("WorldConfig"));

services.AddLogging(builder =>
{
    builder.AddConsole();
    builder.SetMinimumLevel(LogLevel.Information);
});

services.AddHttpClient<WikiCollector>();

services.AddSingleton<IConfigLoader, ConfigLoader>();
services.AddSingleton<ICollector, WikiCollector>();
services.AddSingleton<ICleaner, HtmlCleaner>();
services.AddSingleton<IAnonymizer, TermAnonymizer>();
services.AddSingleton<IExporter, FileExporter>();
services.AddSingleton<KnowledgePipeline>();

var provider = services.BuildServiceProvider();

var pipeline = provider.GetRequiredService<KnowledgePipeline>();
await pipeline.RunAsync(args);
return 0;
