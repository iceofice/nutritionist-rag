using System.Text.RegularExpressions;
using NutritionistRag.Models;

namespace NutritionistRag.Services;

public sealed class MarkdownChunker
{
    private const int TargetWords = 140;
    private const int OverlapWords = 25;

    public IReadOnlyList<KnowledgeChunk> Chunk(KnowledgeRecord record)
    {
        var normalized = Regex.Replace(record.Content.Trim(), @"\r\n?", "\n");
        var sections = Regex.Split(normalized, @"(?=^#{1,6}\s+)", RegexOptions.Multiline)
            .Select(section => section.Trim())
            .Where(section => !string.IsNullOrWhiteSpace(section));

        var chunks = new List<KnowledgeChunk>();
        foreach (var section in sections)
        {
            foreach (var text in SplitByWords(section))
            {
                chunks.Add(new KnowledgeChunk(record.Id, record.Title, chunks.Count, text));
            }
        }

        if (chunks.Count == 0 && !string.IsNullOrWhiteSpace(normalized))
        {
            chunks.AddRange(SplitByWords(normalized)
                .Select((text, index) => new KnowledgeChunk(record.Id, record.Title, index, text)));
        }

        return chunks;
    }

    private static IEnumerable<string> SplitByWords(string text)
    {
        var words = Regex.Matches(text, @"\S+").Select(match => match.Value).ToArray();
        if (words.Length <= TargetWords)
        {
            yield return text.Trim();
            yield break;
        }

        var start = 0;
        while (start < words.Length)
        {
            var take = Math.Min(TargetWords, words.Length - start);
            yield return string.Join(' ', words.Skip(start).Take(take));
            if (start + take >= words.Length)
            {
                yield break;
            }

            start += TargetWords - OverlapWords;
        }
    }
}
