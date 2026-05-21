# Nutritionist RAG

A small ASP.NET Core app for building a local markdown knowledge base and chatting with it in a RAG-style flow.

## Features

- Add records by uploading `.md` files.
- Add records by typing markdown manually.
- Store records locally in `Data/records.json`.
- Split markdown into overlapping chunks.
- Search chunks with a simple lexical scorer.
- Chat with retrieved context and source snippets.

## Run

Install the .NET 8 SDK, then run:

```bash
dotnet run
```

Open the URL printed by ASP.NET Core, usually:

```text
http://localhost:5000
```

## How It Works

The app stores raw markdown records, chunks them by heading and word count, then scores chunks against the user's query. The chat endpoint retrieves the top chunks and returns an answer grounded in those snippets.

This first version is local-first and does not require an external AI API key. To make the chat more natural later, add an LLM service that receives the retrieved chunks as context and asks the model to answer only from that context.
