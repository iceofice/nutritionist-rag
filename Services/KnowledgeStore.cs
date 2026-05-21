using System.Text.Json;
using NutritionistRag.Models;

namespace NutritionistRag.Services;

public sealed class KnowledgeStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _dataPath;
    private readonly MarkdownChunker _chunker;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private List<KnowledgeRecord> _records = [];
    private List<KnowledgeChunk> _chunks = [];

    public KnowledgeStore(IWebHostEnvironment environment, MarkdownChunker chunker)
    {
        Directory.CreateDirectory(Path.Combine(environment.ContentRootPath, "Data"));
        _dataPath = Path.Combine(environment.ContentRootPath, "Data", "records.json");
        _chunker = chunker;
    }

    public async Task InitializeAsync()
    {
        if (!File.Exists(_dataPath))
        {
            return;
        }

        await using var stream = File.OpenRead(_dataPath);
        _records = await JsonSerializer.DeserializeAsync<List<KnowledgeRecord>>(stream, JsonOptions) ?? [];
        RebuildChunks();
    }

    public IReadOnlyList<KnowledgeRecord> Records => _records;

    public async Task<KnowledgeRecord> AddAsync(string title, string content, string sourceType)
    {
        var record = new KnowledgeRecord(
            Guid.NewGuid().ToString("N"),
            string.IsNullOrWhiteSpace(title) ? "Untitled record" : title.Trim(),
            content.Trim(),
            sourceType,
            DateTimeOffset.UtcNow);

        await _lock.WaitAsync();
        try
        {
            _records.Add(record);
            _chunks.AddRange(_chunker.Chunk(record));
            await SaveAsync();
            return record;
        }
        finally
        {
            _lock.Release();
        }
    }

    public IReadOnlyList<SearchResult> Search(string query, int limit = 6)
    {
        var queryTerms = Tokenize(query).ToArray();
        if (queryTerms.Length == 0)
        {
            return [];
        }

        return _chunks
            .Select(chunk => ToResult(chunk, queryTerms))
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.RecordTitle)
            .Take(limit)
            .ToArray();
    }

    private SearchResult ToResult(KnowledgeChunk chunk, IReadOnlyCollection<string> queryTerms)
    {
        var chunkTerms = Tokenize(chunk.Text).ToArray();
        if (chunkTerms.Length == 0)
        {
            return new SearchResult(chunk.RecordId, chunk.RecordTitle, chunk.Index, chunk.Text, 0);
        }

        var counts = chunkTerms.GroupBy(term => term).ToDictionary(group => group.Key, group => group.Count());
        var matched = queryTerms.Sum(term => counts.TryGetValue(term, out var count) ? Math.Log(1 + count) : 0);
        var coverage = queryTerms.Count(term => counts.ContainsKey(term)) / (double)queryTerms.Count;
        var score = matched * 0.75 + coverage * 2.0;

        return new SearchResult(chunk.RecordId, chunk.RecordTitle, chunk.Index, chunk.Text, Math.Round(score, 3));
    }

    private void RebuildChunks()
    {
        _chunks = _records.SelectMany(_chunker.Chunk).ToList();
    }

    private async Task SaveAsync()
    {
        await using var stream = File.Create(_dataPath);
        await JsonSerializer.SerializeAsync(stream, _records, JsonOptions);
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        foreach (var word in text.ToLowerInvariant().Split([' ', '\n', '\r', '\t', '.', ',', ';', ':', '!', '?', '(', ')', '[', ']', '{', '}', '/', '\\', '-', '_', '"', '\''], StringSplitOptions.RemoveEmptyEntries))
        {
            if (word.Length > 2)
            {
                yield return word;
            }
        }
    }
}
