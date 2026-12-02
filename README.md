# GIS Data Integration Demo

An original .NET 9 API that imports fictional location records from multiple sources. It models the small but important integration boundary: validate, normalize, identify, upsert, and explain each batch result.

> **Independent portfolio work.** My SIEHS GIS dashboard work involved map queries, facility visibility, and tracking integration. This repository uses an invented source contract and synthetic coordinates. It does not expose organizational SQL, provider mappings, facilities, or data.

**Professional context:** I worked with .NET 8/ASP.NET Core, SQL Server, interactive maps, provider-backed vehicle views, facility filtering, and role-based administration. This demo extracts the reusable integration concern: turning imperfect source records into consistent query data.

## Architecture and data flow

```mermaid
flowchart LR
  Source[Sample source batch] --> API[POST /api/imports]
  API --> Validate[Validate coordinates and fields]
  Validate --> Normalize[Normalize source, ID, address]
  Normalize --> Dedup[Detect duplicate keys in batch]
  Dedup --> Upsert[Create / update / unchanged]
  Upsert --> Store[In-memory record store]
  Store --> Query[Records and source summary]
```

The record key is `(normalized source, normalized external ID)`. Replaying an unchanged batch does not alter `UpdatedAt`. A changed address or coordinate updates the same record. Duplicate keys within one batch are rejected with their input index, so results are deterministic and diagnosable. Import and query snapshots use one lock to keep counts consistent in this single-process demo.

| Concern | Implemented behavior |
| --- | --- |
| Validation | Required strings and lengths, finite latitude/longitude in world ranges |
| Normalization | Trim/uppercase source and ID; collapse address whitespace |
| Result | Created, updated, unchanged, rejected with reason, stored total |
| Persistence | In-memory only; no SQL or Redis dependency |

For a production pipeline, a staging table, SQL unique constraint, transactional batch writes, retry policy, and source-specific adapters would replace the in-memory store. Those integrations are **design considerations**, not implemented features here.

## Run

Requires .NET 9 SDK. Run `dotnet run` from this folder.

## API

| Method | Route | Purpose |
| --- | --- | --- |
| GET | /health | Health check |
| POST | /api/imports | Validate and upsert 1-1000 records |
| GET | /api/records | List normalized records |
| GET | /api/summary | Count records by source |

Example import request: `[{"source":"Sample A","externalId":"001","address":"10 Example Street","latitude":0.5,"longitude":0.5}]`.

The process resets on restart. Run `dotnet test tests/GisDataIntegration.Tests/GisDataIntegration.Tests.csproj` for replay, update, and duplicate cases.
