# GIS Data Integration Demo

An original ASP.NET Core API for importing fictional source records. It validates coordinates, normalizes text, and deduplicates on source plus external ID.

## Run

Requires .NET 9 SDK. Run dotnet run from this folder.

## API

| Method | Route | Purpose |
| --- | --- | --- |
| GET | /health | Health check |
| POST | /api/imports | Validate and upsert a JSON array |
| GET | /api/records | List normalized records |
| GET | /api/summary | Count records by source |

Example import request: [{"source":"Sample A","externalId":"001","address":"10 Example Street","latitude":0.5,"longitude":0.5}].

The API stores data in memory and resets when the process stops.

## Scope

Written from scratch with synthetic records. It contains no employer source code, database connections, real addresses, or integration credentials.
