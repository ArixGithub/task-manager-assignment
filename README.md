# Task Manager

A full-stack task management application.

## Architecture

| Layer | Technology |
|---|---|
| Frontend | React 18 + Vite + Redux Toolkit (RTK Query) + MUI v5 |
| Backend API | .NET 8 — Controller-based Web API |
| Worker Service | .NET 8 — BackgroundService |
| Database | SQL Server 2022 (EF Core Code-First) |
| Messaging | RabbitMQ (durable queue) |
| Infrastructure | Docker Compose (SQL Server + RabbitMQ) |

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/)

## Setup & Run

### 1. Start infrastructure

```bash
docker compose up -d
```

This starts SQL Server on port `1433` and RabbitMQ on ports `5672` / `15672`.
RabbitMQ management UI: http://localhost:15672 (guest / guest)

### 2. Run the API

```bash
cd TaskManager.API
dotnet run
```

Migrations run automatically on startup. Swagger UI: http://localhost:5290/swagger

### 3. Run the Worker Service

```bash
cd TaskManager.Worker
dotnet run
```

### 4. Run the Frontend

```bash
cd frontend
npm install
npm run dev
```

App: http://localhost:5173

### 5. Run Tests

```bash
cd TaskManager.Tests
dotnet test
```

---

## SQL Query — Tasks with ≥ 2 Tags

### T-SQL

```sql
SELECT
    t.Id,
    t.Title,
    t.DueDate,
    t.Priority,
    t.Status,
    COUNT(tt.TagId)                                   AS TagCount,
    STRING_AGG(tg.Name, ', ') WITHIN GROUP (ORDER BY tg.Name) AS Tags
FROM Tasks t
JOIN TaskTags tt ON tt.TaskId = t.Id
JOIN Tags    tg ON tg.Id      = tt.TagId
WHERE t.IsDeleted = 0
GROUP BY t.Id, t.Title, t.DueDate, t.Priority, t.Status
HAVING COUNT(tt.TagId) >= 2
ORDER BY TagCount DESC;
```

### LINQ (via API)

`GET /api/tasks/multi-tagged` — runs the equivalent EF LINQ query.

---

## RabbitMQ Demo

To trigger the Worker's overdue-task notification:

1. Create a task via the UI or API with a **future** due date.
2. Either wait for the due date to pass, or update the `DueDate` directly in the DB:
   ```sql
   UPDATE Tasks SET DueDate = DATEADD(day, -1, GETUTCDATE()) WHERE Id = 1;
   ```
3. Within the next polling interval (default 60s), the Worker logs:
   ```
   Hi, your Task is due: {Task.Title} (Id: {Task.Id})
   ```

---

## Design Decisions

### Soft Delete
Tasks are never physically deleted. `IsDeleted = true` + `DeletedAt` timestamp are set on DELETE. An EF global query filter (`!IsDeleted`) ensures soft-deleted tasks are invisible to all queries without any extra `Where` clauses.

### Idempotent Consumer + `NotifiedAt` Pattern
To prevent duplicate notifications even with multiple Worker instances running concurrently:

1. **Publisher**: updates `NotifiedAt` with `UPDATE WHERE NotifiedAt IS NULL` — a single atomic SQL statement. Only the instance that wins the race will publish the message.
2. **Consumer**: before logging, re-checks that `NotifiedAt` is set in the DB. If another instance beat it, the message is discarded.

Together these guarantee **exactly-once** logging even under concurrent Workers.

### Validation Strategy
- **FluentValidation** handles sync field rules (required, max length, future-date check on CREATE) in the API pipeline.
- Foreign-key existence checks (user, tags) are validated in the service layer to avoid the async-validator limitation of FluentValidation's ASP.NET auto-pipeline.
- The **frontend** mirrors the same rules using **yup** + **react-hook-form**, giving immediate feedback without a round-trip.
