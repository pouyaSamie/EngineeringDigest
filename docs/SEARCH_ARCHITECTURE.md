# Search Architecture

## Storage

The operational ingestion data and knowledge data now share the PostgreSQL `engineering_digest` database. The application keeps a separate `KnowledgeDbContext` and migrations history table for the knowledge schema.

Embedding values are currently stored as PostgreSQL `text` columns containing vector literals for:

- `TitleEmbedding`
- `BodyEmbedding`
- `KeyTakeawaysEmbedding`

The `IKnowledgeStore` abstraction is in place so a future pgvector migration can replace these text columns with native vector storage and indexes without changing application workflows.

## Search modes

### Full text search

Full text search checks title, body markdown, and key takeaways. Filters can narrow by category and tags.

### Semantic search

Semantic search embeds the user query through `IEmbeddingProvider`, compares it with stored title/body/takeaway vector literals, and sorts by highest cosine similarity. The C# scorer provides deterministic fallback behavior for tests and development while the persistence boundary remains ready for native PostgreSQL vector support later.

## Reindexing

- `RebuildKnowledgeEmbeddings` generates missing embeddings in batches.
- `ReindexKnowledge` promotes all approved articles, rebuilds related article links, and updates learning path membership.

## Analytics

Knowledge analytics records search queries and displays:

- search frequency
- most viewed articles
- most useful articles
- topic popularity
