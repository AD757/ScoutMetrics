# ScoutMetrics

**Football Player Intelligence Platform**

Search, scout and compare professional football players across Europe's top five leagues. Built with real data from the API-Football database.

> **Live demo:** [scoutmetrics.vercel.app](https://scoutmetrics.vercel.app)

---

## What it does

- Browse 24 featured players across the Premier League, La Liga, Bundesliga, Serie A and Ligue 1
- Search the full API-Football player database by name (4+ characters)
- View complete player profiles with 2023/24 season statistics
- Compare two players side by side with animated stat bars
- Build a personal scouting shortlist with notes

---

## Tech stack

| Layer | Technology |
|---|---|
| Frontend | Next.js 15 · React 19 · TypeScript · Tailwind CSS |
| Backend | ASP.NET Core 10 · C# · Entity Framework Core |
| Database | PostgreSQL 16 |
| Data | API-Football v3 (api-sports.io) |
| Infrastructure | Docker · Docker Compose |

---

## Getting started

### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop) installed and running
- An API-Football API key — free tier available at [api-football.com](https://www.api-football.com)

### 1. Clone the repo

```bash
git clone https://github.com/AD757/ScoutMetrics.git
cd ScoutMetrics
```

### 2. Configure environment

```bash
cp .env.example .env
```

Open `.env` and replace `YOUR_API_FOOTBALL_KEY_HERE` with your API-Football key:

```env
ApiFootball__ApiKey=your_actual_key_here
```

Everything else in `.env` works out of the box for local development.

### 3. Start the application

```bash
docker compose up --build
```

This builds and starts three containers:

| Container | URL |
|---|---|
| Frontend | http://localhost:3000 |
| Backend API | http://localhost:5000 |
| PostgreSQL | localhost:5432 |

First start takes a few minutes to build the images. Subsequent starts are faster:

```bash
docker compose up
```

### 4. Stop the application

```bash
docker compose down
```

To also remove the database volume (resets all data):

```bash
docker compose down -v
```

---

## API-Football free tier notes

The free tier provides **100 requests per day**. The application caches all player data in PostgreSQL for 7 days, so the quota is only consumed when new players are looked up or cached data expires.

The free tier serves **2023/24 season statistics** (API-Football labels this as `season=2023`). All stats displayed in ScoutMetrics correspond to the 2023/24 season.

Player search requires a minimum of **4 characters** — this is an API-Football requirement.

---

## Project structure

```
ScoutMetrics/
├── backend/
│   ├── ScoutMetrics.Api/        # ASP.NET Core API
│   │   ├── Controllers/         # REST endpoints
│   │   ├── Services/            # Business logic + API-Football integration
│   │   ├── Data/                # EF Core entities and migrations
│   │   └── Configuration/       # Season config
│   └── ScoutMetrics.Tests/      # xUnit integration tests
├── frontend/
│   └── src/
│       ├── app/                 # Next.js app router pages
│       ├── features/            # Feature-grouped components and hooks
│       ├── components/          # Shared UI components
│       ├── services/            # API client functions
│       └── types/               # TypeScript types
├── docker-compose.yml
└── .env.example
```

---

## Running tests

```bash
dotnet test backend/ScoutMetrics.Tests
```

19 tests covering player service caching, upsert race conditions, league priority selection and data integrity.

---

## Environment variables

| Variable | Description | Default |
|---|---|---|
| `POSTGRES_DB` | Database name | `scoutmetrics` |
| `POSTGRES_USER` | Database user | `scoutmetrics` |
| `POSTGRES_PASSWORD` | Database password | `scoutmetrics_dev` |
| `ConnectionStrings__DefaultConnection` | Full Postgres connection string | _(set automatically)_ |
| `ApiFootball__ApiKey` | Your API-Football key | **Required** |
| `NEXT_PUBLIC_API_URL` | Backend URL seen by the browser | `http://localhost:5000` |

---

## License

MIT
