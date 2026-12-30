# TotsToTops Backend

ASP.NET Core Web API (.NET 9, satisfies the .NET 8+ requirement) using Clean/Onion Architecture, EF Core, and SQL Server.

## Layout

| Project | Responsibility |
|---|---|
| `TotsToTops.Domain` | Entities, enums, auditing base type. Zero external dependencies. |
| `TotsToTops.Application` | `ITotsToTopsDbContext` persistence abstraction, DTOs, FluentValidation, application services. |
| `TotsToTops.Infrastructure` | EF Core `TotsToTopsDbContext`, entity configurations, migrations, SQL Server wiring. |
| `TotsToTops.WebApi` | HTTP host: controllers, OpenAPI, health check, DI composition root. |

Dependency flow: `WebApi -> Infrastructure -> Application -> Domain`. The Domain layer depends on nothing.

## Database

- Provider: SQL Server via EF Core (`Microsoft.EntityFrameworkCore.SqlServer`).
- Default connection (LocalDB): `Server=(localdb)\MSSQLLocalDB;Database=TotsToTops;...` in `TotsToTops.WebApi/appsettings.json`. Override with `ConnectionStrings__DefaultConnection` or `TOTSTOTOPS_CONNECTION_STRING` (design-time factory only).
- Schema: nine tables — `Boards`, `ClassLevels`, `Subjects`, `SkillTags`, `QuestionSets`, `Questions`, `WorkflowGraphs`, `StudentAttempts`, `StudentAnswers` — plus `__EFMigrationsHistory`.
- Every entity carries `Id`, `CreatedAt`, `UpdatedAt`, `Status` (`Draft=0 | Published=1 | Archived=2`); `TotsToTopsDbContext` stamps `CreatedAt`/`UpdatedAt` on save.
- JSON payloads (SurveyJS schema/question JSON, options, correct answer, ngx-vflow nodes/edges, selected answer) are stored as `nvarchar(max)` string columns.

## Commands

```powershell
cd backend
dotnet restore TotsToTops.sln
dotnet build TotsToTops.sln -c Release
dotnet run --project TotsToTops.WebApi   # http://localhost:<port>/health, /openapi/v1.json in Development
```

## Migrations (dotnet-ef)

```powershell
dotnet tool install --global dotnet-ef   # once
dotnet ef migrations add <Name> --project TotsToTops.Infrastructure --startup-project TotsToTops.WebApi --output-dir Persistence\Migrations
dotnet ef database update --project TotsToTops.Infrastructure --startup-project TotsToTops.WebApi
```

The initial migration is `InitialCreate`; an idempotent SQL script of it is in `database/InitialCreate.sql`.

## Notes

- Curriculum (boards, classes, subjects, skills, question sets, questions, workflows) is database-driven and admin-configurable — clients must never hardcode it.
- The API applies EF migrations and runs the idempotent curriculum initializer at startup. It seeds ICSE/CBSE, Class 1/2, and Mathematics, English, and Environmental Studies for both Class 1 boards, including main questions, remedial Booster sets, and a low-score workflow.
- Admin routes are rooted at `/api`: `boards`, `classes`, `subjects`, `skill-tags`, `question-sets`, `questions`, and `workflows`. These support list/detail reads and create/update/delete operations; question sets and workflows also have `/api/question-sets/{id}/publish` and `/api/workflows/{id}/publish` lifecycle actions.
- `POST /api/questions/bulk-import` accepts a JSON `BulkImportRequest`, or `text/csv` with `questionSetId` in the query string. CSV headers are `PromptText,SkillTagCode,Options,CorrectAnswer` (required) plus optional `SkillTagName,HintText,ExplanationText,ImageUrl,AudioUrl,Difficulty,DisplayOrder,Points`. `Options` must be a JSON array of `{ "value": "...", "text": "..." }` objects and `CorrectAnswer` valid JSON.
- API validation and exception responses use RFC 7807 Problem Details; the Development OpenAPI document is available at `/openapi/v1.json`.
- `StudentAnswer.Flag`: `Normal=0 | LikelyGuessed=1 | NeedsConceptualHelp=2`.
- `QuestionSet.Type`: `Main=0 | Booster=1` (remedial booster sets).
