using NutritionistRag.Models;

namespace NutritionistRag.Services;

public sealed class RagChatService
{
    private readonly KnowledgeStore _store;

    public RagChatService(KnowledgeStore store)
    {
        _store = store;
    }

    public ChatResponse Answer(string message)
    {
        var sources = _store.Search(message, limit: 5);
        if (sources.Count == 0)
        {
            return new ChatResponse(
                "I could not find anything relevant in your records yet. Add a markdown file or manual note, then ask again.",
                sources);
        }

        var answer = BuildGroundedAnswer(message, sources);
        return new ChatResponse(answer, sources);
    }

    private static string BuildGroundedAnswer(string message, IReadOnlyList<SearchResult> sources)
    {
        var sourceLines = sources
            .Select((source, index) => $"{index + 1}. {source.RecordTitle}: {Summarize(source.Text)}")
            .ToArray();

        return $"""
        Based on the records I found, here is the most relevant context for: "{message}"

        {string.Join("\n\n", sourceLines)}

        Use the source snippets below to verify the answer. This local version retrieves and grounds responses from your records; you can later plug in an LLM to turn the same retrieved context into a more conversational answer.
        """;
    }

    private static string Summarize(string text)
    {
        var cleaned = text.Replace("\n", " ").Trim();
        return cleaned.Length <= 360 ? cleaned : cleaned[..357] + "...";
    }
}
