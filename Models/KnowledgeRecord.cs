namespace NutritionistRag.Models;

public sealed record KnowledgeRecord(
    string Id,
    string Title,
    string Content,
    string SourceType,
    DateTimeOffset CreatedAt);

public sealed record KnowledgeChunk(
    string RecordId,
    string RecordTitle,
    int Index,
    string Text);

public sealed record SearchResult(
    string RecordId,
    string RecordTitle,
    int ChunkIndex,
    string Text,
    double Score);

public sealed record AddManualRecordRequest(string Title, string Content);

public sealed record ChatRequest(string Message);

public sealed record ChatResponse(string Answer, IReadOnlyList<SearchResult> Sources);
