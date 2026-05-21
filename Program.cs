using NutritionistRag.Models;
using NutritionistRag.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<MarkdownChunker>();
builder.Services.AddSingleton<KnowledgeStore>();
builder.Services.AddSingleton<RagChatService>();

var app = builder.Build();

var store = app.Services.GetRequiredService<KnowledgeStore>();
await store.InitializeAsync();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/records", (KnowledgeStore knowledgeStore) => knowledgeStore.Records);

app.MapPost("/api/records/manual", async (AddManualRecordRequest request, KnowledgeStore knowledgeStore) =>
{
    if (string.IsNullOrWhiteSpace(request.Content))
    {
        return Results.BadRequest(new { error = "Content is required." });
    }

    var record = await knowledgeStore.AddAsync(request.Title, request.Content, "manual");
    return Results.Created($"/api/records/{record.Id}", record);
});

app.MapPost("/api/records/upload", async (HttpRequest request, KnowledgeStore knowledgeStore) =>
{
    if (!request.HasFormContentType)
    {
        return Results.BadRequest(new { error = "Expected multipart form data." });
    }

    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("file");
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { error = "A markdown file is required." });
    }

    if (!Path.GetExtension(file.FileName).Equals(".md", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { error = "Only .md files are supported." });
    }

    using var reader = new StreamReader(file.OpenReadStream());
    var content = await reader.ReadToEndAsync();
    var title = Path.GetFileNameWithoutExtension(file.FileName);
    var record = await knowledgeStore.AddAsync(title, content, "markdown-upload");

    return Results.Created($"/api/records/{record.Id}", record);
});

app.MapGet("/api/search", (string q, KnowledgeStore knowledgeStore) =>
{
    if (string.IsNullOrWhiteSpace(q))
    {
        return Results.Ok(Array.Empty<SearchResult>());
    }

    return Results.Ok(knowledgeStore.Search(q));
});

app.MapPost("/api/chat", (ChatRequest request, RagChatService chatService) =>
{
    if (string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest(new { error = "Message is required." });
    }

    return Results.Ok(chatService.Answer(request.Message));
});

app.Run();
