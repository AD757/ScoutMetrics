# ScoutMetrics

**Football Player Intelligence Portfolio**

A full-stack application for scouting and analysing football players, backed by API-Football data.

## Status

**Phase 1 — Foundation** ✅  
Infrastructure is in place: Next.js frontend, ASP.NET Core backend, PostgreSQL via EF Core, Docker Compose orchestration.

## Quick Start

1. Copy the example env file and fill in your API key:
   ```bash
   cp .env.example .env
   # Edit .env and replace YOUR_API_FOOTBALL_KEY_HERE with your key
   ```

2. Start all services:
   ```bash
   docker compose up
   ```

The frontend runs on http://localhost:3000 and the backend on http://localhost:5000.
