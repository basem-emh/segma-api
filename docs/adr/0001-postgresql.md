# ADR-0001: PostgreSQL instead of SQL Server

- **Status:** Accepted — 2026-11-30
- **Context:** The engineering standards default to SQL Server, "or PostgreSQL with a written decision". SEGMA's Level 3 needs semantic search (vectors) over Arabic/English content, and the platform must be deployable in any country (possible data-residency requirements in the Gulf).
- **Decision:** PostgreSQL 17 with Npgsql/EF Core, one database, one schema per module (`directory`, `engagement`, `identity`), snake_case naming.
- **Alternatives:** SQL Server 2025 (has a vector type, but licensing cost and fewer managed hosting options in the region).
- **Consequences:** `pgvector` can be added in Level 3 without changing database. Arrays (`text[]`) and `jsonb` are used where they simplify the model. The team writes PostgreSQL-flavoured raw SQL only where unavoidable (outbox `FOR UPDATE SKIP LOCKED`).
